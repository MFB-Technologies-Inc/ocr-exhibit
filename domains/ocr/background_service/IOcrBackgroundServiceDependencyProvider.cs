#nullable enable
using ocrapp.domains.document;
using ocrapp.infrastructure.sql;
using NodaTime;

namespace ocrapp.domains.ocr.background_service;

/// <summary>
/// Contract to interact with OcrBackgroundService dependencies
/// </summary>
public interface IOcrBackgroundServiceDependencyProvider
{
    /// <inheritdoc cref="IDocumentFileService"/>>
    public IDocumentFileService DocumentFileService { get; }

    /// <inheritdoc cref="IDbAccessor"/>
    public IDbAccessor Db { get; }

    /// <inheritdoc cref="IClock"/>
    public IClock Clock { get; }
}