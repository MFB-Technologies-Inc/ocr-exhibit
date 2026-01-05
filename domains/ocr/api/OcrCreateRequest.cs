#nullable enable
using ocrapp.common;
using Microsoft.AspNetCore.Http;
using System.ComponentModel.DataAnnotations;
using System.Diagnostics.CodeAnalysis;

namespace ocrapp.domains.ocr.api;

/// <summary>
/// Create OCR request DTO
/// </summary>
public class OcrCreateRequest
{
    /// <summary>
    /// The matter id of the new source document. Applicable to new file upload only.
    /// </summary>
    /// <example>1</example>
    [Range(1, int.MaxValue)]
    [AllowNull]
    public int? MatterId { get; set; }

    /// <summary>
    /// The external id of the new source document. Applicable to new file upload only.
    /// </summary>
    [Range(1, 50)]
    [AllowNull]
    public string? ExternalId { get; set; }

    /// <summary>
    /// The existing document id of the document to perform OCR. (If populated, all other properties are ignored and uses the source document's info)
    /// </summary>
    /// <example>1</example>
    [Range(1, int.MaxValue)]
    [AllowNull]
    public int? SourceDocumentId { get; set; }

    /// <summary>
    /// The multi part form bytes. (If populated, other form fields are used to create a source document and SourceDocumentId must be null)
    /// </summary>
    [AllowNull]
    public IFormFile? File { get; set; } = null;

    /// <summary>
    /// The filename of the new source document. Applicable to new file upload only.
    /// </summary>
    ///<example>SamplePdf.pdf</example>
    [MaxLength(100)]
    [MinLength(5)]
    [AllowNull]
    public string? FileName { get; set; }

    /// <summary>
    /// The document title of the new source document. Applicable to new file upload only. 
    /// </summary>
    ///<example>A Sample Document</example>
    [MaxLength(150)]
    [MinLength(0)]
    [AllowNull]
    public string? Title { get; set; }

    /// <summary>
    /// Flags whether the resource is only accessible by the author of the new source document. Applicable to new file upload only.
    /// </summary>
    [AllowNull]
    public bool? Private { get; set; }

    /// <summary>
    /// Permission level available to non-owner users of the new source document. Applicable to new file upload only.
    /// </summary>
    public Permission Permission { get; set; }

    /// <summary>
    /// When true, the permission overrides the private flag for setting permissions of the new source document. Applicable to new file upload only.
    /// </summary>
    public bool UsePermission { get; set; }
}