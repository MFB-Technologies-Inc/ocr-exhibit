#nullable enable
using Dapper.Contrib.Extensions;

namespace ocrapp.infrastructure.queue;

/// <summary>
/// POCO representing id and associated QueueTask data in the an IQueueService
/// </summary>
[Table("ocr_queue")]
public class QueueItem
{
    /// <summary>
    /// The id representing a data item in the queue for direct access
    /// </summary>
    [ExplicitKey]
    public int Id { get; set; }

    /// <summary>
    /// The serialized data storing the item to be queued
    /// </summary>
    public string QueueTask { get; set; } = string.Empty;

    /// <summary>
    /// Parameterless constructor for deserialization
    /// </summary>
    public QueueItem() { }
}
