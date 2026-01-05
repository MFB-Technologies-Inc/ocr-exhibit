#nullable enable
using Dapper.Contrib.Extensions;
using NodaTime;

namespace ocrapp.infrastructure.queue;

/// <summary>
/// Represents a base queue task in a queue service
/// </summary>
abstract public class BaseQueueTask
{
    /// <summary>
    /// Id of the queued task
    /// </summary>
    [ExplicitKey]
    public int Id { get; set; }

    /// <summary>
    /// Status of a queued task item
    /// </summary>
    public QueueTaskStatus TaskStatus { get; set; } = QueueTaskStatus.Created;

    /// <summary>
    /// The author of the task
    /// </summary>
    public int UserId { get; set; }

    /// <summary>
    /// The creation timestamp
    /// </summary>
    [Dapper.Editable(true)]
    public Instant CreatedAt { get; set; }

    /// <summary>
    /// The updated timestamp
    /// </summary>
    [Dapper.Editable(true)]
    public Instant UpdatedAt { get; set; }
}