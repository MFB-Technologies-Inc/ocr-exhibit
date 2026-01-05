#nullable enable

namespace ocrapp.infrastructure.queue;

/// <summary>
/// Settings to be used for queue service polling
/// </summary>
public class QueueServiceSettings
{
    /// <summary>
    /// The maximum number of queued ocr tasks that will be assigned at one time for processing
    /// /// </summary>
    public int MaximumQueueServiceBatchSize { get; set; } = 1;

    /// <summary>
    /// The polling speed of the queue service in seconds
    /// /// </summary>
    public int QueuePollingInterval { get; set; } = 5;
}
