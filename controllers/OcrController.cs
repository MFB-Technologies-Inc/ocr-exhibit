#nullable enable
using ocrapp.domains.ocr.api;
using ocrapp.domains.ocr.common;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace ocrapp.api.web.controllers;

/// <summary>
/// REST API controller for OCR task management
/// </summary>
/// <remarks>
/// YOUR_AUTHORIZATION_LOGIC_HERE
///
/// Add authentication/authorization attributes to this controller:
///
/// Class-level attributes (apply to all endpoints):
/// - [Authorize] - Require authenticated user
/// - [Authorize(Roles = "OcrUser")] - Require specific role
/// - [Authorize(Policy = "CanAccessOcr")] - Require specific policy
///
/// Method-level attributes (apply to specific endpoints):
/// - [AllowAnonymous] - Override class-level to allow anonymous access
/// - [Authorize(Roles = "Admin")] - Require admin role for specific endpoint
///
/// Example:
/// [Authorize]
/// [Route("api/ocr")]
/// public class OcrController : ControllerBase
/// {
///     [AllowAnonymous]
///     [HttpGet("status")]
///     public IActionResult GetStatus() { ... }
/// }
/// </remarks>
[Route("api/ocr")]
[Produces("application/json")]
[ApiController]
// YOUR_AUTHORIZATION_LOGIC_HERE - Add [Authorize] attribute here
public class OcrController(IOcrService ocrService) : ControllerBase
{
    private readonly IOcrService _ocrService = ocrService;

    /// <summary>
    /// Gets OCR task information when the user has read access to the source document
    /// </summary>
    /// <param name="ids">The ids of the OCR tasks</param>
    /// <param name="includeArchived">Whether to include OCR tasks with archived source documents</param>
    /// <returns>List of OCRTaskResources</returns>
    [SwaggerOperation("Primary OCR task GET endpoint which is used to get ocr task information when the user has read access to the source document.")]
    [SwaggerResponse(StatusCodes.Status200OK, "200 standard with OCR task data in body.", typeof(List<OcrTaskResource>))]
    [SwaggerResponse(StatusCodes.Status403Forbidden, "Forbidden if user is not a valid user in the application.")]
    [HttpGet]
    public async Task<IActionResult> Get(
        [FromQuery, SwaggerParameter("OCR task ids", Required = true)] int[] ids,
        [FromQuery, SwaggerParameter("whether to include OCR tasks with archived source documents in the result")] bool includeArchived = false)
    {
        return await _ocrService.Read(ids, includeArchived);
    }

    /// <summary>
    /// Retrieves the completed OCR document record from the source document's id
    /// </summary>
    /// <param name="sourceDocumentId">The source document id to find OCR results for</param>
    /// <param name="includeArchived">Whether to include archived documents</param>
    /// <returns>List of completed OCR documents</returns>
    [SwaggerResponse(StatusCodes.Status200OK, "200 standard with document data in the body.", typeof(List<OcrDocumentResource>))]
    [SwaggerResponse(StatusCodes.Status403Forbidden, "Forbidden if user is not a valid user in the application.")]
    [SwaggerResponse(StatusCodes.Status404NotFound, "An OCR document doesn't exist, hasn't completed OCR processing yet, or the source document is archived and includeArchived is false.")]
    [HttpGet("ocrdocument")]
    public async Task<IActionResult> GetOcrDocument(
        [FromQuery, SwaggerParameter("OCR source document sourceDocumentId", Required = true)] int sourceDocumentId,
        [FromQuery, SwaggerParameter("whether to include a source document that has been archived")] bool includeArchived = false)
    {
        return await _ocrService.ReadCompletedDocuments(sourceDocumentId, includeArchived);
    }

    /// <summary>
    /// Creates a new OcrTask to be queued for OCR processing
    /// </summary>
    /// <param name="ocrRequest">The required data to create a new OCR task</param>
    /// <returns>The created OcrTask</returns>
    /// <remarks>
    /// Accepts multipart/form-data with either:
    /// - A file upload (File property) for new documents
    /// - A SourceDocumentId for existing documents
    /// </remarks>
    [SwaggerOperation("Primary OCR task POST endpoint which is used to create a new OCR queued task.")]
    [SwaggerResponse(StatusCodes.Status201Created, "201 standard with new OCR task data in body.", typeof(OcrTaskResource))]
    [SwaggerResponse(StatusCodes.Status400BadRequest, "Bad request returned if validation errors are contained in the post OcrTask body.")]
    [SwaggerResponse(StatusCodes.Status403Forbidden, "Forbidden if user is not a valid user in the application.")]
    [SwaggerResponse(StatusCodes.Status404NotFound, "The document to perform OCR does not exist or is archived.")]
    [HttpPost]
    public async Task<IActionResult> Post([FromForm] OcrCreateRequest ocrRequest)
    {
        return await _ocrService.Create(ocrRequest);
    }

    /// <summary>
    /// Removes queued OCR tasks that the user has permission to modify by id
    /// </summary>
    /// <param name="ids">The ids of the OCR tasks to remove</param>
    /// <returns>The ids of the successfully removed OCR tasks</returns>
    /// <remarks>
    /// Only removes tasks in Queued status. Tasks already processing, completed,
    /// or failed cannot be deleted through this endpoint.
    /// </remarks>
    [SwaggerOperation("Primary OCR task DELETE endpoint which is used to remove queued OCR tasks.")]
    [SwaggerResponse(StatusCodes.Status200OK, "Successfully removed OCR tasks.", typeof(List<int>))]
    [SwaggerResponse(StatusCodes.Status403Forbidden, "Forbidden if user is not a valid user in the application.")]
    [HttpDelete]
    public async Task<IActionResult> Delete(
        [FromQuery, SwaggerParameter("OCR queue task ids", Required = true)] int[] ids)
    {
        return await _ocrService.Delete(ids);
    }

    /// <summary>
    /// Removes all queued OCR tasks that the user has permission to modify
    /// </summary>
    /// <returns>The ids of the successfully removed OCR tasks</returns>
    [SwaggerOperation("OCR task clear endpoint which is used to remove all queued OCR tasks.")]
    [SwaggerResponse(StatusCodes.Status200OK, "Successfully removed OCR tasks.", typeof(List<int>))]
    [SwaggerResponse(StatusCodes.Status403Forbidden, "Forbidden if user is not a valid user in the application.")]
    [HttpDelete("clear")]
    public async Task<IActionResult> Clear()
    {
        return await _ocrService.Clear();
    }
}
