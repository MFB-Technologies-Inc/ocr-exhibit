#nullable enable
using ocrapp.domains.ocr.common;
using ocrapp.infrastructure.sql;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;
using NodaTime;
using NodaTime.Serialization.JsonNet;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using static ocrapp.common.Constants;

namespace ocrapp.infrastructure.queue;

/// <summary>
/// SQL-based queue service implementation providing pub/sub functionality for task processing
/// </summary>
/// <remarks>
/// Key Design Patterns:
/// 1. Uses SQL database table as durable message queue
/// 2. Event-driven notification via TaskDequeued event
/// 3. Atomic DELETE with OUTPUT clause prevents race conditions in multi-instance scenarios
/// 4. Configurable polling interval and batch size
///
/// Database Tables:
/// - ocr_queue: Holds queued task items (id, queueTask JSON)
/// - ocr_tasks: Holds task metadata and status
///
/// Serialization:
/// Tasks are serialized to JSON using Newtonsoft.Json with camelCase property names
/// and NodaTime support for temporal data types.
/// </remarks>
public class SqlQueueService : IQueueService
{
    private readonly QueueServiceSettings _settings;
    private readonly IDbAccessor _db;
    private readonly ILogger<SqlQueueService> _logger;
    private readonly JsonSerializerSettings _jsonSettings;

    /// <summary>
    /// Event raised when a queue task is removed from the queue and ready for processing
    /// </summary>
    /// <remarks>
    /// Subscribers should register handlers to process dequeued tasks.
    /// The event is raised asynchronously for each task in the batch.
    /// </remarks>
    public event Func<BaseQueueTask, CancellationToken, Task>? TaskDequeued;

    /// <summary>
    /// Default constructor for DI and serialization settings
    /// </summary>
    /// <param name="options">Queue service configuration settings</param>
    /// <param name="db">Database accessor for queue operations</param>
    /// <param name="logger">Logger for operational visibility</param>
    public SqlQueueService(IOptions<QueueServiceSettings> options, IDbAccessor db, ILogger<SqlQueueService> logger)
    {
        _settings = options.Value;
        _db = db;
        _logger = logger;
        _jsonSettings = new JsonSerializerSettings
        {
            ContractResolver = new CamelCasePropertyNamesContractResolver(),
            NullValueHandling = NullValueHandling.Include
        }.ConfigureForNodaTime(DateTimeZoneProviders.Tzdb);
    }

    ///<inheritdoc cref="IQueueService.ReadAll"/>
    public async Task<IEnumerable<BaseQueueTask>> ReadAll()
    {
        var queueTasks = new List<BaseQueueTask>();
        var allItems = await _db.GetAll<QueueItem>();
        foreach(var item in allItems)
        {
            // Deserialize task from JSON - using concrete OcrQueueTask type
            // If you have multiple task types, consider a type discriminator pattern
            var task = JsonConvert.DeserializeObject<OcrQueueTask>(item.QueueTask, _jsonSettings);
            if (task != null)
                queueTasks.Add(task);
        }

        return queueTasks.OrderBy(qt => qt.Id);
    }

    ///<inheritdoc cref="IQueueService.Enqueue"/>
    public async Task<bool> Enqueue(BaseQueueTask task)
    {
        try
        {
            // Serialize task to JSON for storage
            var json = JsonConvert.SerializeObject((OcrQueueTask)task, _jsonSettings);
            await _db.InsertExplicitKey(new QueueItem { Id = task.Id, QueueTask = json });
            _logger.LogInformation(OcrEnqueueSuccess, task.Id);
            return true;
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, OcrEnqueueException, task.Id, exception.Message);
            return false;
        }
    }

    ///<inheritdoc cref="IQueueService.Remove"/>
    public async Task<bool> Remove(int id)
    {
        try
        {
            var item = await _db.Get<QueueItem>(id);
            if (item == null)
                return false;

            await _db.Delete<QueueItem>(id);
            _logger.LogInformation(OcrRemovedFromQueueSuccess, id);
            return true;
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, OcrRemoveByIdFailure, id);
            return false;
        }
    }

    ///<inheritdoc cref="IQueueService.Clear"/>
    public async Task<bool> Clear()
    {
        try
        {
            await _db.Execute(ClearSqlQueue, new());
            _logger.LogInformation(OcrClearSuccess);
            return true;
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, OcrClearFailure);
            return false;
        }
    }

    ///<inheritdoc cref="IQueueService.Exists"/>
    public async Task<bool> Exists(int id)
    {
        try
        {
            var item = await _db.Get<QueueItem>(id);
            return item != null;
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, OcrExistsFailure);
            return false;
        }
    }

    ///<inheritdoc cref="IQueueService.RaiseTaskQueuedEvent"/>
    public async Task<bool> RaiseTaskQueuedEvent(CancellationToken stoppingToken)
    {
        // stoppingToken = CancellationToken.None means it's an API call (manual trigger)
        // Called from the background service will always have a CancellationToken
        IEnumerable<QueueItem>? queueItems;
        try
        {
            // Check if OCR is already processing to prevent overload
            if (await IsOcrProcessing() && stoppingToken == CancellationToken.None)
                return false;

            // Fetch batch of queued items based on configured batch size
            queueItems = await _db.GetFromQuery<QueueItem>
                (GetQueuedOcrTasks, new { BatchSize = _settings.MaximumQueueServiceBatchSize });

            _logger.LogDebug(OcrQueueServiceHeartBeat);
        }
        catch (Exception exception)
        {
            _logger.LogWarning(exception, OcrQueueServiceDbNoAccess);
            return false;
        }

        if (queueItems == null || !queueItems.Any())
            return false;

        await ProcessQueueTaskBatch(queueItems, stoppingToken);
        return true;
    }

    ///<inheritdoc cref="IQueueService.Subscribe"/>
    public async Task Subscribe(CancellationToken stoppingToken)
    {
        // Main polling loop - runs until cancellation is requested
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                // Poll every {QueuePollingInterval} seconds
                // Task.Yield() releases to main thread for low resource environments
                await Task.Yield();
                await Task.Delay(TimeSpan.FromSeconds(_settings.QueuePollingInterval), stoppingToken);
                await RaiseTaskQueuedEvent(stoppingToken);
            }
            catch (OperationCanceledException exception) when (stoppingToken.IsCancellationRequested)
            {
                _logger.LogInformation(exception, OcrSubscriptionCancelled);
                break;
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, OcrQueueServiceUnexpectedError);
                break;
            }
        }
    }

    /// <summary>
    /// Processes a queue batch notifying subscribers when there is a valid batch,
    /// avoiding race conditions with multiple subscribers using atomic DELETE
    /// </summary>
    /// <param name="queueItems">Items to process</param>
    /// <param name="stoppingToken">Cancellation token</param>
    /// <returns></returns>
    private async Task ProcessQueueTaskBatch(IEnumerable<QueueItem> queueItems, CancellationToken stoppingToken)
    {
        foreach (var item in queueItems)
        {
            // Atomic delete from queue - returns deleted ID or null if already deleted
            // This prevents multiple subscribers from processing the same item
            // Uses SQL: DELETE ... OUTPUT deleted.id WHERE id = @Id
            var deletedId = await _db.ExecuteScaler(DeleteQueueItemAtomic, new { item.Id });
            if (deletedId == null)
                continue;

            // Deserialize and invoke event handler
            var task = JsonConvert.DeserializeObject<OcrQueueTask>(item.QueueTask, _jsonSettings);
            if (task != null && TaskDequeued != null)
            {
                // Fire-and-forget pattern for async event notification
                _ = Task.Run(async () =>
                {
                    try
                    {
                        if (!stoppingToken.IsCancellationRequested)
                            await TaskDequeued.Invoke(task, stoppingToken);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Failed to raise task queued event for OCR queue task: {TaskId}", task.Id);
                    }
                }, stoppingToken);
            }
        }
    }

    /// <summary>
    /// Gets a boolean value showing if subscribers are currently processing tasks
    /// </summary>
    /// <returns>True if any task is in Processing status</returns>
    private async Task<bool> IsOcrProcessing()
    {
        return (await _db.ExecuteScaler(OcrGetCountOfTasksInProcessingStatus, new { QueueTaskStatus = QueueTaskStatus.Processing })) > 0;
    }
}
