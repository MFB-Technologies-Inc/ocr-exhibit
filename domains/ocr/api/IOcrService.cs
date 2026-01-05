#nullable enable
using Microsoft.AspNetCore.Mvc;
using System.Threading.Tasks;

namespace ocrapp.domains.ocr.api;

/// <summary>
/// Defines the operations contract for an OCR api service
/// </summary>
public interface IOcrService
{
    /// <summary>
    /// Reads any requested tasks from the db
    /// </summary>
    /// <param name="ids"></param>
    /// <param name="includeArchived"></param>
    /// <returns></returns>
    public Task<IActionResult> Read(int[] ids, bool includeArchived = false);

    /// <summary>
    /// Creates a new OCR task and adds it to the queue
    /// </summary>
    /// <param name="ocrRequest"></param>
    /// <returns></returns>
    public Task<IActionResult> Create(OcrCreateRequest ocrRequest);

    /// <summary>
    /// Removes any requested unprocessed tasks for the current user from the queue and updates the task statuses to cancelled
    /// </summary>
    /// <param name="ids"></param>
    /// <returns></returns>
    public Task<IActionResult> Delete(int[] ids);

    /// <summary>
    /// Removes all unprocessed tasks for the current user from the queue and updates the task statuses to cancelled
    /// </summary>
    /// <returns></returns>
    public Task<IActionResult> Clear();

    /// <summary>
    /// Reads an OcrDocument record from the source document's id
    /// </summary>
    /// <param name="sourceDocumentId"></param>
    /// <param name="includeArchived"></param>
    /// <returns>The OCR version of the source document provided</returns>
    public Task<IActionResult> ReadCompletedDocuments(int sourceDocumentId, bool includeArchived = false);
}
