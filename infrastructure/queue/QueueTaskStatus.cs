#nullable enable
namespace ocrapp.infrastructure.queue;

/// <summary>
/// Status of a queue task item
/// </summary>
public enum QueueTaskStatus
{
    /// <summary>
    /// Task created but has not been queued yet
    /// </summary>
    Created = 0,
    /// <summary>
    /// Task queued but unprocessed
    /// </summary>
    Queued = 1,
    /// <summary>
    /// Task processing has started
    /// </summary>
    Processing = 2,
    /// <summary>
    /// The task has been completed
    /// </summary>
    Completed = 3,
    /// <summary>
    /// The task failed processing
    /// </summary>
    Failed = 4,
    /// <summary>
    /// The task was cancelled
    /// </summary>
    Cancelled = 5
}