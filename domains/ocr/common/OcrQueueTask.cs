#nullable enable
using ocrapp.infrastructure.queue;
using Dapper.Contrib.Extensions;

namespace ocrapp.domains.ocr.common;

/// <summary>
/// Represents an OCR service queued task
/// </summary>
[Table("ocr_tasks")]
public class OcrQueueTask : BaseQueueTask
{
    /// <summary>
    /// The source document id to perform OCR on
    /// </summary>
    public int SourceDocumentId { get; set; }

    /// <summary>
    /// The completed OcrDocument id
    /// </summary>
    public int? OcrDocumentId { get; set; } = null;

    /// <summary>
    /// The external OCR provider service type name
    /// </summary>
    public string OcrProviderName { get; set; } = string.Empty;

    /// <summary>
    /// GUID indentifying the OcrBackgroundService instance processing the task
    /// </summary>
    public string? ServiceGuid { get; set; } = null;

    /// <summary>
    /// Parameterless constructor for deserialization
    /// </summary>
    public OcrQueueTask(){}
}
