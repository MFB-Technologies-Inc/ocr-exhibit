#nullable enable
using ocrapp.domains.ocr.common;
using ocrapp.infrastructure.queue;
using NodaTime;
using System;
using System.ComponentModel.DataAnnotations;

namespace ocrapp.domains.ocr.api;

/// <summary>
/// Represents an ocr task API resource
/// </summary>
public class OcrTaskResource
{
    /// <summary>
    /// Id of the queued task
    /// </summary>
    [Required]
    [Range(1, int.MaxValue)]
    public int Id { get; set; }

    /// <summary>
    /// The author of the task
    /// </summary>
    [Required]
    [Range(1, int.MaxValue)]
    public int UserId { get; set; }

    /// <summary>
    /// The source document id to perform OCR on
    /// </summary>
    [Required]
    [Range(1, int.MaxValue)]
    public int SourceDocumentId { get; set; }

    /// <summary>
    /// The completed document id
    /// </summary>
    [Required]
    [Range(1, int.MaxValue)]
    public int? OcrDocumentId { get; set; } = null;

    /// <summary>
    /// The external OCR provider service type name
    /// </summary>
    [Required]
    [MinLength(0)]
    [MaxLength(50)]
    public string OcrProviderName { get; set; } = string.Empty;

    /// <summary>
    /// Status of a queued task item
    /// </summary>
    [Required]
    public QueueTaskStatus TaskStatus { get; set; }

    /// <summary>
    /// The created at date
    /// </summary>
    [Required]
    public Instant CreatedAt { get; set; }

    /// <summary>
    /// The updated at date
    /// </summary>
    [Required]
    public Instant UpdatedAt { get; set; }

    /// <summary>
    /// The GUID indentifying the OcrBackgroundService instance processing the task
    /// </summary>
    [Required]
    public string? OcrServiceInstanceGuid { get; set; }

    /// <summary>
    /// Parameterless constructor for deserialization
    /// </summary>
    public OcrTaskResource() { }

    /// <summary>
    /// Public constructor
    /// </summary>
    /// <param name="queueTask"></param>
    public OcrTaskResource(OcrQueueTask queueTask)
    {
        Id = queueTask.Id;
        UserId = queueTask.UserId;
        SourceDocumentId = queueTask.SourceDocumentId;
        OcrDocumentId = queueTask.OcrDocumentId;
        OcrProviderName = queueTask.OcrProviderName;
        TaskStatus = queueTask.TaskStatus;
        CreatedAt = queueTask.CreatedAt;
        UpdatedAt = queueTask.UpdatedAt;
        OcrServiceInstanceGuid = queueTask.ServiceGuid;
    }
}