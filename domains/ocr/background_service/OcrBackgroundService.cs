#nullable enable
using ocrapp.domains.document;
using ocrapp.domains.ocr.common;
using ocrapp.domains.ocr.providers;
using ocrapp.domains.user;
using ocrapp.infrastructure.queue;
using ocrapp.infrastructure.sql;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NodaTime;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using static ocrapp.common.Constants;

namespace ocrapp.domains.ocr.background_service;

/// <summary>
/// Background service providing processing of OCR queued task requests
/// </summary>
public class OcrBackgroundService : BackgroundService
{
    private readonly IQueueService _queueService;
    private readonly IDocumentFileService _documentFileService;
    private readonly OcrServiceSettings _ocrSettings;
    private readonly List<IOcrProvider> _ocrProviders = [];
    private readonly IDbAccessor _db;
    private readonly IClock _clock;
    private readonly ILogger<OcrBackgroundService> _logger;
    private readonly SemaphoreSlim _acquisitionLock = new(1, 1);

    /// <summary>
    /// Constant unique identifier for the lifetime of the current instance of the service
    /// Supports scalability (multiple service instance processing)
    /// </summary>
    private static readonly string ServiceGuid = Guid.NewGuid().ToString().ToUpper();

    /// <summary>
    /// Primary constructor for DI
    /// </summary>
    /// <param name="queueService"></param>
    /// <param name="factory"></param>
    /// <param name="settings"></param>
    /// <param name="dependencyProvider"></param>
    /// <param name="logger"></param>
    public OcrBackgroundService(IQueueService queueService, IOcrProviderFactory factory, IOptions<OcrServiceSettings> settings,
        IOcrBackgroundServiceDependencyProvider dependencyProvider, ILogger<OcrBackgroundService> logger)
    {
        _queueService = queueService;
        _documentFileService = dependencyProvider.DocumentFileService;
        _ocrSettings = settings.Value;
        _db = dependencyProvider.Db;
        _clock = dependencyProvider.Clock;
        _logger = logger;

        InitializeService(factory);
    }

    /// <summary>
    /// Starts the application performing necessary startup actions
    /// </summary>
    /// <param name="cancellationToken"></param>
    /// <returns></returns>
    public override async Task StartAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation(OcrStartingService, ServiceGuid);
        _queueService.TaskDequeued += Execute;
        await ClearIncompleteQueueTasks();
        await base.StartAsync(cancellationToken);
        _logger.LogInformation(OcrStartupMessage);
    }

    /// <summary>
    /// Stops the application and performs any necessary cleanup operations asynchronously.
    /// </summary>
    /// <param name="cancellationToken">A token that can be used to signal the operation should be canceled.</param>
    /// <returns></returns>
    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation(OcrStoppingService);
        _queueService.TaskDequeued -= Execute;
        _acquisitionLock.Dispose();
        await base.StopAsync(cancellationToken);
    }

    ///<inheritdoc cref="BackgroundService.ExecuteAsync"/>
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await _queueService.Subscribe(stoppingToken);
    }

    /// <summary>
    /// Delegated action executed when the queue service subscription raises the task queued event
    /// </summary>
    /// <param name="taskRequest"></param>
    /// <param name="cancellationToken"></param>
    /// <returns></returns>
    private async Task Execute(BaseQueueTask taskRequest, CancellationToken cancellationToken)
    {
        var (ocrTask, sourceDocument) = await ValidateOcrTask(taskRequest);
        if (sourceDocument == null)
        {
            if (ocrTask != null)
                await UpdateTaskStatusToFailed(ocrTask);
            else
                _logger.LogWarning(OcrValidationFailure);

            return;
        }

        await ProcessOcrRequest(ocrTask!, sourceDocument, cancellationToken);
    }

    /// <summary>
    /// Adds OCR providers from factory
    /// </summary>
    /// <param name="factory"></param>
    private void InitializeService(IOcrProviderFactory factory)
    {
        foreach (var providerType in _ocrSettings.OcrProviders)
        {
            if (providerType != OcrProviderType.None)
            {
                var provider = factory.CreateProvider(providerType);
                if (provider != null)
                {
                    _logger.LogInformation(OcrInitializedProvider, providerType);
                    _ocrProviders.Add(provider);
                }
            }
        }
    }

    /// <summary>
    /// Primary provider processing control logic supporting user configurable retry
    /// </summary>
    /// <param name="ocrTask"></param>
    /// <param name="sourceDocument"></param>
    /// <param name="cancellationToken"></param>
    /// <returns></returns>
    private async Task ProcessOcrRequest(OcrQueueTask ocrTask, Document sourceDocument, CancellationToken cancellationToken)
    {
        //Will retry OCR providers on failure based on config settings
        int attempt = 0;
        bool cancel = false;
        while (attempt < _ocrSettings.MaxOcrRetryAttempts && !cancel && !cancellationToken.IsCancellationRequested)
        {
            foreach (var ocrProvider in _ocrProviders)
            {
                try
                {
                    if (await RunOcrProvider(ocrProvider, sourceDocument, ocrTask.Id, cancellationToken))
                        return;
                }
                catch (Exception exception)
                {
                    _logger.LogWarning(exception, OcrProviderFailure, ocrProvider.Name, ocrTask.Id, attempt + 1, exception.Message);
                }
            }

            var taskStatus = (await _db.Get<OcrQueueTask>(ocrTask.Id))?.TaskStatus;
            cancel = taskStatus.HasValue && taskStatus.Value == QueueTaskStatus.Cancelled;
            attempt = await ProcessDelay(attempt, ocrTask.Id);
        }

        cancel = cancel || cancellationToken.IsCancellationRequested;
        if (!cancel)
        {
            await UpdateTaskStatusToFailed(ocrTask);
            return;
        }

        _logger.LogInformation(OcrTaskCancelled, ocrTask.Id);
    }

    /// <summary>
    /// Runs a specific OCR provider once
    /// </summary>
    /// <param name="ocrProvider"></param>
    /// <param name="sourceDocument"></param>
    /// <param name="ocrTaskId"></param>
    /// <param name="cancellationToken"></param>
    /// <returns>flag indicating if the current task process should exit</returns>
    private async Task<bool> RunOcrProvider(IOcrProvider ocrProvider, Document sourceDocument, int ocrTaskId, CancellationToken cancellationToken)
    {
        //Check task exists -> retry to be certain it isn't lagging
        var ocrTask = await _db.Get<OcrQueueTask>(ocrTaskId);
        if (ocrTask == null)
            return false;

        //Set this services GUID id for the task
        if (string.IsNullOrEmpty(ocrTask.ServiceGuid))
            ocrTask.ServiceGuid = ServiceGuid;

        //Is service already completed/cancelled/failed by another task before this service instance tried to process it or another
        //service instance has already acquired this task
        if (ocrTask.TaskStatus > QueueTaskStatus.Processing ||
            (ocrTask.TaskStatus == QueueTaskStatus.Queued && !await TrySetTaskStatusToProcessing(ocrProvider, ocrTask, cancellationToken)))
        {
            _logger.LogInformation(OcrAlreadyClaimedOrCompleted, ocrTask.Id, ocrTask.TaskStatus);
            return true;
        }

        //Check file location is a text string
        if (string.IsNullOrEmpty(sourceDocument.FileLocation))
            return false;

        //Get the physical document stream
        await using var inputStream = await _documentFileService.GetDocumentStream(sourceDocument.MatterId, sourceDocument.FileLocation);
        if (inputStream == null)
        {
            _logger.LogWarning(OcrNullInputStreamFailure, ocrProvider.Name);
            return false;
        }

        //Process the document
        await using Stream? processedStream = new MemoryStream();
        await ocrProvider.ProcessAsync(ocrTask.Id, sourceDocument, inputStream, processedStream, cancellationToken);

        //Check output stream & insert new document and OCR document record
        if (processedStream.Length != 0)
        {
            var ocrDocument = await SaveDocumentFile(sourceDocument, processedStream);
            var ocrDocumentId = await InsertOcrDocumentModel(ocrTask, ocrDocument);

            //If overwrite is set, remove prior OCR tasks/documents except the most recent if OCR is run more than once on a source document
            if(_ocrSettings.OverwriteOcrDocuments)
                await RemovePreviousOcrResources(sourceDocument);

            _logger.LogInformation(OcrProcessingCompleted, ocrDocumentId, ocrTaskId);
            return true;
        }

        //Check if should retry processing OCR on a retry-able failure
        var nextProvider = GetNextOcrProviderName(ocrProvider);
        if (!string.IsNullOrEmpty(nextProvider))
        {
            _logger.LogWarning(OcrTryingNextProvider, ocrProvider.Name, ocrTask.Id, nextProvider);
        }

        //Cancel if client doesn't want retry (no other OCR provider available)
        return false;
    }

    /// <summary>
    /// Removes prior OCR tasks/documents except the most recent
    /// </summary>
    /// <param name="sourceDocument">The source document on which to run OCR</param>
    /// <returns></returns>
    private async Task RemovePreviousOcrResources(Document sourceDocument)
    {
        using var scope = RepositoryUtil.CreateTransactionScope(200);
        var ocrTasks = (await _db.GetAll<OcrQueueTask>(ReadOcrTasksWhereClause, new { sourceDocument.Id })).ToList();
        if (ocrTasks.Count > 1)
        {
            //delete all but task[0] (most recent)
            foreach (var id in ocrTasks.Skip(1).Select(task => task.Id))
            {
                await _db.Delete<OcrQueueTask>(id);
                _logger.LogInformation("Successfully deleted previous OcrTask id: {Id}", id);
            }
        }

        var ocrDocuments = (await _db.GetAll<OcrDocument>(ReadOcrDocumentsWhereClause, new { sourceDocument.Id })).ToList();
        if (ocrDocuments.Count > 1)
        {
            //delete all OCR docs except ocrDocument[0] (most recent)
            foreach (var document in ocrDocuments.Skip(1))
            {
                //Delete the physical OCR file
                var deletedPath = await _documentFileService.DeleteDocument(sourceDocument.MatterId, document.FileLocation);

                //Now delete the OCR document record
                if (!string.IsNullOrEmpty(deletedPath))
                {
                    _logger.LogInformation("Successfully deleted previous OCR document file: {Path}", deletedPath);
                    await _db.Delete<OcrDocument>(document.Id);
                    _logger.LogInformation("Successfully deleted previous OcrDocument record id: {Id}", document.Id);
                }
            }
        }

        scope.Complete();
    }

    /// <summary>
    /// Attempts to acquire the specified queued OCR ocrTask for this service instance 
    /// </summary>
    /// <param name="ocrProvider"></param>
    /// <param name="ocrTask"></param>
    /// <param name="cancellationToken"></param>
    /// <returns>flag indicating if this instance acquired access</returns>
    private async Task<bool> TrySetTaskStatusToProcessing(IOcrProvider ocrProvider, OcrQueueTask ocrTask, CancellationToken cancellationToken)
    {
        //lock required to avoid update collisions on multi-instance usage
        try
        {
            await _acquisitionLock.WaitAsync(cancellationToken);
            var rowsAffected = await _db.Execute(OcrTaskStatusUpdate,
                new
                {
                    TaskStatus = QueueTaskStatus.Processing,
                    UpdatedAt = _clock.GetCurrentInstant(),
                    ServiceGuid,
                    OcrProviderName = ocrProvider.Name,
                    ocrTask.Id,
                    QueuedStatus = QueueTaskStatus.Queued
                });

            if (rowsAffected == 1)
            {
                //Avoid DB round trip
                ocrTask.OcrProviderName = ocrProvider.Name;
                ocrTask.ServiceGuid = ServiceGuid;
                _logger.LogInformation(OcrProcessingTask, ocrProvider.Name, ServiceGuid, ocrTask.Id);
                return true;
            }

            _logger.LogWarning(OcrProcessingStatusFailure, ocrTask.Id);
            return false;
        }
        finally
        {
            _acquisitionLock.Release();
        }
    }

    /// <summary>
    /// Processes retry delay with logging
    /// </summary>
    /// <param name="attempt"></param>
    /// <param name="taskId"></param>
    /// <returns>the incremented attempt number</returns>
    private async Task<int> ProcessDelay(int attempt, int taskId)
    {
        attempt++;
        if (attempt < _ocrSettings.MaxOcrRetryAttempts)
        {
            int delay = _ocrSettings.RetryDelay * (int)Math.Pow(2, attempt - 1);
            _logger.LogInformation(OcrTaskRetry, taskId, attempt + 1, delay);
            await Task.Delay(delay);
        }
        return attempt;
    }

    /// <summary>
    /// Validates the OCR ocrTask
    /// </summary>
    /// <param name="taskRequest"></param>
    /// <returns></returns>
    private async Task<(OcrQueueTask?, Document?)> ValidateOcrTask(BaseQueueTask taskRequest)
    {
        //Validate queue ocrTask is OcrQueueTask
        if (taskRequest is not OcrQueueTask ocrTask)
            return (null, null);

        var sourceDocument = await _db.Get<Document>(ocrTask.SourceDocumentId);
        var user = await _db.Get<User>(ocrTask.UserId);

        //Validate document & user
        if (user == null || sourceDocument == null || sourceDocument.Archived || string.IsNullOrEmpty(sourceDocument.FileLocation))
            return (ocrTask, null);

        // Note: User access was already validated when the task was enqueued in the API layer (OcrService.Create)
        // Background service processes pre-authorized tasks, so no need to re-validate user access here

        return (ocrTask, sourceDocument);
    }

    /// <summary>
    /// Updates the ocrTask status to failed
    /// </summary>
    /// <param name="ocrTask"></param>
    /// <returns></returns>
    private async Task UpdateTaskStatusToFailed(OcrQueueTask ocrTask)
    {
        ocrTask.TaskStatus = QueueTaskStatus.Failed;
        ocrTask.UpdatedAt = _clock.GetCurrentInstant();
        await _db.Update(ocrTask);
        _logger.LogError(OcrTaskFailure, ocrTask.Id);
    }

    /// <summary>
    /// Sets all incomplete OCR ocrTask status fields to cancelled and clears the queue of any open tasks
    /// Note: Occurs if client stops the web api with incomplete tasks but queue service is not restarted (Enqueue event does not re-trigger)
    /// </summary>
    /// <returns></returns>
    private async Task ClearIncompleteQueueTasks()
    {
        //Ensure db ocr tasks that are not complete, failed, or cancelled are marked as cancelled
        var cancelledTasks = (await _db.GetAll<OcrQueueTask>(OcrIncompleteWhereClause,
            new { TaskStatus = (int)QueueTaskStatus.Completed })).ToList();

        foreach (var task in cancelledTasks)
        {
            task.TaskStatus = QueueTaskStatus.Cancelled;
            task.UpdatedAt = _clock.GetCurrentInstant();
            await _db.Update(task);
        }

        //ensure incomplete queue entries are cleared
        await _queueService.Clear();
        _logger.LogInformation(OcrClearIncompleteTasksSuccess);
    }

    /// <summary>
    /// Inserts the OcrDocument record marking the ocrTask status as completed
    /// </summary>
    /// <param name="ocrTask"></param>
    /// <param name="ocrDocument"></param>
    /// <returns>id of the new OCR document</returns>
    private async Task<int> InsertOcrDocumentModel(OcrQueueTask ocrTask, OcrDocument ocrDocument)
    {
        using var scope = RepositoryUtil.CreateTransactionScope(120);
        var ocrDocumentId = await _db.Insert(ocrDocument);
        ocrTask.TaskStatus = QueueTaskStatus.Completed;
        ocrTask.OcrDocumentId = (int)ocrDocumentId;
        ocrTask.UpdatedAt = _clock.GetCurrentInstant();
        await _db.Update(ocrTask);
        scope.Complete();

        return (int)ocrDocumentId;
    }

    /// <summary>
    /// Saves the OcrDocument file and returns the associated OcrDocument model
    /// </summary>
    /// <param name="sourceDocument"></param>
    /// <param name="processedStream"></param>
    /// <returns>OcrDocument</returns>
    private async Task<OcrDocument> SaveDocumentFile(Document sourceDocument, Stream processedStream)
    {
        //save ocr Document; output ocr file is always pdf format
        var filename = Path.ChangeExtension(sourceDocument.FileName!, ".pdf");
        var fileLocation = await _documentFileService.SaveDocument(sourceDocument.MatterId, filename, processedStream);
        var ocrDocument = new OcrDocument
        {
            Id = 0,
            DocumentId = sourceDocument.Id,
            FileLocation = fileLocation,
            CreatedAt = _clock.GetCurrentInstant(),
            ContentSize = (int)processedStream.Length
        };

        return ocrDocument;
    }

    /// <summary>
    /// Gets the name of the next applicable IOcrProvider when a secondary provider exists
    /// </summary>
    /// <param name="currentItem"></param>
    /// <returns></returns>
    private string GetNextOcrProviderName(IOcrProvider currentItem)
    {
        var index = _ocrProviders.IndexOf(currentItem);
        if (index + 1 < _ocrProviders.Count)
            return _ocrProviders[index + 1].Name;

        return string.Empty;
    }
}