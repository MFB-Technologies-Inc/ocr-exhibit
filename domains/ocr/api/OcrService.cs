#nullable enable
using ocrapp.common;
using ocrapp.domains.document;
using ocrapp.domains.ocr.common;
using ocrapp.domains.user;
using ocrapp.infrastructure.queue;
using ocrapp.infrastructure.sql;
using AutoMapper;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using NodaTime;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using static ocrapp.common.Constants;

namespace ocrapp.domains.ocr.api;

/// <summary>
/// Service to provide OCR services to the web API
/// </summary>
/// <remarks>
/// Default constructor for DI
///
/// YOUR_AUTHORIZATION_LOGIC_HERE
/// Inject your authorization service and implement access checks at the points marked below.
/// </remarks>
/// <param name="queueService"></param>
/// <param name="fileService"></param>
/// <param name="contextAccessor"></param>
/// <param name="db"></param>
/// <param name="clock"></param>
/// <param name="logger"></param>
public class OcrService(IQueueService queueService, IAuthorizedFileService fileService,
    IHttpContextAccessor contextAccessor, IDbAccessor db, IClock clock, ILogger<OcrService> logger) : IOcrService
{
    private readonly IMapper _mapper = new MapperConfiguration(c => { c.CreateMap<OcrCreateRequest, Document>(); }).CreateMapper();

    private HttpContext HttpContext => ContextAccessor.HttpContext ?? new DefaultHttpContext();
    private IHttpContextAccessor ContextAccessor { get; } = contextAccessor;

    ///<inheritdoc cref="IOcrService.Read"/>
    public async Task<IActionResult> Read(int[] ids, bool includeArchived = false)
    {
        var tasks = new List<OcrTaskResource>();
        foreach (var id in ids)
        {
            var ocrTask = await db.Get<OcrQueueTask>(id);
            if (ocrTask == null)
                continue;

            var document = await db.Get<Document>(ocrTask.SourceDocumentId);
            if(document == null || (!includeArchived && document.Archived))
                continue;

            // YOUR_AUTHORIZATION_LOGIC_HERE
            // Implement your access control check here to validate:
            // - User has access to the document's parent resource
            // - User has read permissions on the document
            if(await OcrCommonMethods.ValidateUserHasReadAccess(GetUser(), document))
                tasks.Add(new OcrTaskResource(ocrTask));
        }

        return new OkObjectResult(tasks);
    }

    ///<inheritdoc cref="IOcrService.ReadCompletedDocuments"/>
    public async Task<IActionResult> ReadCompletedDocuments(int sourceDocumentId, bool includeArchived = false)
    {
        var ocrTasks = (await db.GetAll<OcrQueueTask>(ReadOcrTasksWhereClause, new { Id = sourceDocumentId })).ToList();

        if (ocrTasks.Count == 0)
            return new NotFoundResult();

        var document = await db.Get<Document>(ocrTasks[0].SourceDocumentId);
        if (document is null || (document.Archived && !includeArchived))
            return new NotFoundResult();

        var tasks = ocrTasks.Select(async ocrTask =>
        {
            var (ocrDocumentResource, userHasReadAccess) = await GetOcrDocumentResource(document, ocrTask);
            return (ocrDocumentResource, userHasReadAccess);
        });

        var results = await Task.WhenAll(tasks);
        var ocrDocumentResources = results
            .Where(r => r.ocrDocumentResource != null && r.userHasReadAccess)
            .Select(r => r.ocrDocumentResource!)
            .ToList();

        return new OkObjectResult(ocrDocumentResources);
    }

    ///<inheritdoc cref="IOcrService.Create"/>
    public async Task<IActionResult> Create(OcrCreateRequest ocrRequest)
    {
        var createRequestError = ValidateOcrFileCreateRequest(ocrRequest);
        if (!string.IsNullOrEmpty(createRequestError))
            return LoggedBadRequestResult(new BadRequestObjectResult(createRequestError));

        var user = GetUser();
        var instant = clock.GetCurrentInstant();
        var ocrTask = new OcrQueueTask
        {
            UserId = user.Id,
            SourceDocumentId = ocrRequest.SourceDocumentId ?? 0,
            CreatedAt = instant,
            UpdatedAt = instant,
        };

        Document? sourceDocument;

        //Create document source file if a new document is uploaded
        if (ocrRequest.File != null)
        {
            if (!TryValidatePermissionRequest(ocrRequest))
                return LoggedBadRequestResult(new BadRequestObjectResult(InvalidPermissionValue));

            var error = await UploadDocument(ocrRequest, user, ocrTask);
            if (!string.IsNullOrEmpty(error))
                return LoggedBadRequestResult(new BadRequestObjectResult(error));
        }
        else
        {
            //Get existing source file and validate access if source file exists
            sourceDocument = await db.Get<Document>(ocrRequest.SourceDocumentId ?? 0);
            if (sourceDocument == null || sourceDocument.Archived)
                return new NotFoundResult();

            var error = await ValidateCreateDocument(sourceDocument, ocrRequest, user);
            if (!string.IsNullOrEmpty(error))
                return LoggedBadRequestResult(new BadRequestObjectResult(error));
        }

        //Create the task and enqueue
        ocrTask.Id = (int)await db.Insert(ocrTask);
        var isEnqueued = await queueService.Enqueue(ocrTask);
        if (isEnqueued)
        {
            ocrTask.TaskStatus = QueueTaskStatus.Queued;
            ocrTask.UpdatedAt = clock.GetCurrentInstant();
            await db.Update(ocrTask);

            var currentOcrTask = await db.Get<OcrQueueTask>(ocrTask.Id);

            if(currentOcrTask != null)
                return new CreatedAtActionResult(null, null, null, new OcrTaskResource(currentOcrTask));
        }

        return LoggedBadRequestResult(new BadRequestObjectResult(OcrTaskNotEnqueued));
    }

    ///<inheritdoc cref="IOcrService.Delete"/>
    public async Task<IActionResult> Delete(int[] ids)
    {
        var deletedIds = new List<int>();
        OcrQueueTask? ocrTask;
        foreach (var id in ids)
        {
            ocrTask = await ValidateDeleteTask(id);
            if(ocrTask != null && ocrTask.TaskStatus < QueueTaskStatus.Processing)
            {
                try
                {
                    await queueService.Remove(id);
                    ocrTask.TaskStatus = QueueTaskStatus.Cancelled;
                    ocrTask.UpdatedAt = clock.GetCurrentInstant();
                    await db.Update(ocrTask);
                }
                catch (Exception exception)
                {
                    logger.LogError(exception, OcrDeleteFailure, id);
                    continue;
                }

                deletedIds.Add(id);
            }
            else
            {
                logger.LogWarning(OcrNotDeleted, ocrTask?.Id);
            }
        }

        return new OkObjectResult(deletedIds);
    }

    ///<inheritdoc cref="IOcrService.Clear"/>
    public async Task<IActionResult> Clear()
    {
        var allOcrTasks = await db.GetAll<OcrQueueTask>(OcrIncompleteWhereClause,
            new { TaskStatus = (int)QueueTaskStatus.Completed });

        return await Delete([.. allOcrTasks.Select(t => t.Id)]);
    }

    /// <summary>
    /// Uploads a new document into the file system needed to perform OCR
    /// </summary>
    /// <param name="ocrRequest"></param>
    /// <param name="user"></param>
    /// <param name="ocrTask"></param>
    /// <returns></returns>
    private async Task<string?> UploadDocument(OcrCreateRequest ocrRequest, User user, OcrQueueTask ocrTask)
    {
        var sourceDocument = _mapper.Map<Document>(ocrRequest);
        sourceDocument.UserId = user.Id;
        sourceDocument.DocumentDate = LocalDate.FromDateTime(DateTime.UtcNow);
        sourceDocument.CreatedAt = clock.GetCurrentInstant();
        sourceDocument.UpdatedAt = clock.GetCurrentInstant();
        sourceDocument.Version = 1;

        await using var stream = ocrRequest.File!.OpenReadStream();

        //validate create document (image type support determined by FileUploadSettings.AllowImageTypes)
        var fileValidationErrors = await fileService.Validate(ocrRequest.File!.FileName, stream);
        if (fileValidationErrors.Count > 0)
            return string.Join(",", fileValidationErrors);

        //validate document resource
        var validationErrors = new DocumentResource(sourceDocument, user, string.Empty).Validate();
        if (validationErrors.Count > 0)
            return string.Join(",", validationErrors);

        // YOUR_AUTHORIZATION_LOGIC_HERE
        // Validate user has access to create documents in this context
        if (!await OcrCommonMethods.ValidateUserHasReadAccess(user, sourceDocument))
            return string.Format(OcrUserNoAccessResult, sourceDocument.Id);

        // Save file (image type support determined by FileUploadSettings.AllowImageTypes)
        sourceDocument.FileLocation = await fileService.Save(sourceDocument.MatterId, ocrRequest.File!.FileName, stream);
        if (string.IsNullOrEmpty(sourceDocument.FileLocation))
            return OcrCouldNotSaveNewDocument;

        sourceDocument.ContentSize = stream != null ? (int)stream.Length : 0;
        ocrTask.SourceDocumentId = (int)await db.Insert(sourceDocument);

        return null;
    }

    /// <summary>
    /// Validates an OCR queue task exists, the associated document exists, and the current user has access for a delete request
    /// </summary>
    /// <param name="id"></param>
    /// <returns></returns>
    private async Task<OcrQueueTask?> ValidateDeleteTask(int id)
    {
        //check task exists
        var ocrTask = await db.Get<OcrQueueTask>(id);
        if (ocrTask == null)
        {
            logger.LogWarning(OcrNullTaskValidationFailure, id, id);
            return null;
        }

        //check task status is not completed/failed/cancelled
        if (ocrTask.TaskStatus >= QueueTaskStatus.Completed)
        {
            logger.LogWarning(OcrNotQueuedValidationFailure, id);
            return null;
        }

        //get document
        var document = await db.Get<Document>(ocrTask.SourceDocumentId);
        if (document == null || document.Archived)
        {
            logger.LogWarning(OcrNoDocumentValidationFailure,
                ocrTask.Id, ocrTask.SourceDocumentId);
            return null;
        }

        // YOUR_AUTHORIZATION_LOGIC_HERE
        // Validate user has write/modify access to the document
        var hasDeleteAccess = await OcrCommonMethods.ValidateUserHasModifyAccess(GetUser(), document);
        if (!hasDeleteAccess)
        {
            logger.LogWarning(OcrUserNoAccessValidationFailure, id);
            return null;
        }

        return ocrTask;
    }

    /// <summary>
    /// Gets the currentUser from the http context
    /// </summary>
    /// <returns></returns>
    private User GetUser()
    {
        return HttpContext.Items[UserContextObject] as User ?? new User();
    }

    /// <summary>
    /// Validates whether a new document is being uploaded or existing document is being used for OCR in a create request exclusively
    /// </summary>
    /// <param name="ocrRequest"></param>
    /// <returns></returns>
    private static string? ValidateOcrFileCreateRequest(OcrCreateRequest ocrRequest)
    {
        ocrRequest.FileName ??= ocrRequest.File?.FileName;
        if (ocrRequest.File == null && (ocrRequest.SourceDocumentId == null || ocrRequest.SourceDocumentId == 0))
        {
            //no file or reference document id provided
            return OcrCreateFileAndSourceDocumentIdNull;
        }

        if (ocrRequest.File != null && (ocrRequest.SourceDocumentId != null || ocrRequest.SourceDocumentId == 0))
        {
            //both a file and a reference document id provided
            return OcrCreateFileandSourceDocumentIdBothProvided;
        }

        return null;
    }

    /// <summary>
    /// Validates that the user has read access to an existing document and has access to the matter
    /// </summary>
    /// <param name="sourceDocument"></param>
    /// <param name="ocrRequest"></param>
    /// <param name="user"></param>
    /// <returns></returns>
    private async Task<string?> ValidateCreateDocument(Document sourceDocument, OcrCreateRequest ocrRequest, User user)
    {
        // YOUR_AUTHORIZATION_LOGIC_HERE
        // Validate user has read access to the source document
        var success = await OcrCommonMethods.ValidateUserHasReadAccess(user, sourceDocument);
        if (!success)
        {
            logger.LogWarning(OcrUserNoAccessLogging, sourceDocument.Id);
            return string.Format(OcrUserNoAccessResult, sourceDocument.Id);
        }

        if (ocrRequest.MatterId.HasValue && ocrRequest.MatterId != sourceDocument.MatterId)
        {
            logger.LogWarning(DocumentExistingFileMatterIdMismatchLogging, ocrRequest.MatterId, sourceDocument.MatterId);
            return string.Format(DocumentExistingFileMatterIdMismatchRtnMsg, ocrRequest.MatterId, sourceDocument.MatterId);
        }

        return null;
    }

    /// <summary>
    /// Validates create request permissions (See MatterResourceService.TryValidatePermissionRequest as reference)
    /// </summary>
    /// <param name="request"></param>
    /// <param name="defaultNonPrivate"></param>
    /// <returns></returns>
    private static bool TryValidatePermissionRequest(OcrCreateRequest request, Permission defaultNonPrivate = Permission.Write)
    {
        //Migration logic to ensure we have valid permission info. Either private flag or permission value with the 'usePermission' flag.
        //UsePermission Should only be needed until the updates have been rolled out yet by the front ends | Future Work Item: #4233
        switch (request.UsePermission)
        {
            case true when request.Permission.IsValid():
                request.Private = request.Permission.IsPrivate();
                break;
            case false when request.Private != null:
                request.Permission = request.Private switch
                {
                    true => Permission.None,
                    false => defaultNonPrivate
                };
                break;
            //If we get this far we are missing both, or the private/permission combo is invalid
            default:
                return false;
        }

        return true;
    }

    /// <summary>
    /// Logs the result and returns a bad request object
    /// </summary>
    /// <param name="result"></param>
    /// <returns></returns>
    private BadRequestObjectResult LoggedBadRequestResult(BadRequestObjectResult result)
    {
        logger.LogWarning(OcrLoggedBadRequestResult, result.Value);
        return result;
    }

    /// <summary>
    /// Gets an OCR document resource from the original document and validates the user has document read access and matter access
    /// </summary>
    /// <param name="document"></param>
    /// <param name="ocrTask"></param>
    /// <returns></returns>
    private async Task<(OcrDocumentResource? OcrDocumentResource, bool UserHasReadAccess)> GetOcrDocumentResource(Document document, OcrQueueTask ocrTask)
    {
        var currentUser = GetUser();
        // YOUR_AUTHORIZATION_LOGIC_HERE
        // Validate user has read access to the document
        if (!await OcrCommonMethods.ValidateUserHasReadAccess(currentUser, document))
            return (null, false);

        if (!ocrTask.OcrDocumentId.HasValue)
            return (null, true);

        var ocrDocument = await db.Get<OcrDocument>(ocrTask.OcrDocumentId.Value);
        return ocrDocument is not null ? (new OcrDocumentResource(ocrDocument), true): (null, true);
    }
}
