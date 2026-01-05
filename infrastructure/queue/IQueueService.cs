#nullable enable
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace ocrapp.infrastructure.queue;

/// <summary>
/// Defines the operations contract for a queue service
/// </summary>
public interface IQueueService
{
    /// <summary>
    /// Event raised when a queue task is removed from the queue to be processed
    /// </summary>
    public event Func<BaseQueueTask, CancellationToken, Task>? TaskDequeued;

    /// <summary>
    /// Reads all tasks in the queue
    /// </summary>
    /// <returns></returns>
    public Task<IEnumerable<BaseQueueTask>> ReadAll();

    /// <summary>
    /// Enqueues a queue task
    /// </summary>
    /// <param name="task"></param>
    /// <returns></returns>
    public Task<bool> Enqueue(BaseQueueTask task);

    /// <summary>
    /// Remove a task from the queue by the task id
    /// </summary>
    /// <param name="id"></param>
    /// <returns>true if removed, false if not</returns>
    public Task<bool> Remove(int id);

    /// <summary>
    /// Clears all data currently in the queue
    /// </summary>
    /// <returns></returns>
    public Task<bool> Clear();

    /// <summary>
    /// Checks if a task exists in the queue by the task id
    /// </summary>
    /// <param name="id"></param>
    /// <returns></returns>
    public Task<bool> Exists(int id);

    /// <summary>
    /// Raises the queued items available event once for any subscribers if any queued items exist immediately
    /// </summary>
    /// <returns></returns>
    public Task<bool> RaiseTaskQueuedEvent(CancellationToken stoppingToken);

    /// <summary>
    /// Subscribes to be notified if an item has been queued
    /// </summary>
    /// <param name="stoppingToken"></param>
    /// <returns></returns>
    public Task Subscribe(CancellationToken stoppingToken);
}