#nullable enable
using ocrapp.domains.document;
using ocrapp.infrastructure.sql;
using NodaTime;

namespace ocrapp.domains.ocr.background_service;

/// <summary>
/// Wrapper class to encapsulate DI for the OcrBackgroundService
/// </summary>
/// <remarks>
/// Primary constructor for DI
/// </remarks>
/// <param name="documentFileService"></param>
/// <param name="db"></param>
/// <param name="clock"></param>
public class OcrBackgroundServiceDependencyProvider(
    IDocumentFileService documentFileService,
    IDbAccessor db,
    IClock clock) : IOcrBackgroundServiceDependencyProvider
{
    /// <inheritdoc cref="IDocumentFileService"/>>
    public IDocumentFileService DocumentFileService { get; } = documentFileService;

    /// <inheritdoc cref="IDbAccessor"/>
    public IDbAccessor Db { get; } = db;

    /// <inheritdoc cref="IClock"/>
    public IClock Clock { get; } = clock;
}