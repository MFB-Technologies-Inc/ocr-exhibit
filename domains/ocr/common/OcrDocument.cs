#nullable enable
using Dapper.Contrib.Extensions;
using NodaTime;

namespace ocrapp.domains.ocr.common;

/// <summary>
/// Represents an OCR Document POCO
/// </summary>
[Table("ocr_documents")]
public class OcrDocument
{
    /// <summary>
    /// The unique Id of the OCR document.
    /// </summary>
    /// <example>1</example>
    [ExplicitKey]
    public int Id { get; set; }

    /// <summary>
    /// The unique Id of the source document
    /// </summary>
    /// <example>1</example>
    public int DocumentId { get; set; }

    /// <summary>
    /// The creation timestamp
    /// </summary>
    [Dapper.Editable(true)]
    public Instant CreatedAt { get; set; }

    /// <summary>
    /// The size of the document resource in bytes
    /// </summary>
    public int ContentSize { get; set; }

    /// <summary>
    /// The physical or virtual file location
    /// </summary>
    public string FileLocation { get; set; } = string.Empty;
}
