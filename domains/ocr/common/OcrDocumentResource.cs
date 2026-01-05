#nullable enable
using NodaTime;
using System;
using System.ComponentModel.DataAnnotations;

namespace ocrapp.domains.ocr.common;

/// <summary>
/// Represents a resource for an OCR document
/// </summary>
public class OcrDocumentResource
{
    /// <summary>
    /// The unique Id of the OCR document
    /// </summary>
    /// <example>1</example>
    [Required]
    [Range(1, int.MaxValue)]
    public int Id { get; set; }

    /// <summary>
    /// The created at date of the OcrDocumentResource
    /// </summary>
    [Required]
    public Instant CreatedAt { get; set; }

    /// <summary>
    /// The size of the document resource in bytes
    /// </summary>
    [Required]
    [Range(1, int.MaxValue)]
    public int? ContentSize { get; set; } = null;

    /// <summary>
    /// The physical or virtual file location
    /// </summary>
    private string FileLocation { get; set; } = string.Empty;

    /// <summary>
    /// Parameterless construction for deserialization
    /// </summary>
    public OcrDocumentResource() { }

    /// <summary>
    /// Initializes a new instance of the OcrDocumentResource class using the specified OCR document.
    /// </summary>
    /// <param name="ocrDocument">The OCR document to be associated with this resource. Cannot be null.</param>
    public OcrDocumentResource(OcrDocument ocrDocument)
    {
        Id = ocrDocument.Id;
        CreatedAt = ocrDocument.CreatedAt;
        ContentSize = ocrDocument.ContentSize;
        FileLocation = ocrDocument.FileLocation;
    }

    /// <summary>
    /// Gets the physical or virtual location of an OcrDocumentResource as a string.
    /// </summary>
    public string GetFileLocation()
    {
        return FileLocation;
    }
}