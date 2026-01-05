#nullable enable

namespace ocrapp.domains.ocr.providers;

/// <summary>
/// Base class with common OCR provider implementations
/// </summary>
public abstract class OcrProviderBase
{
    ///<inheritdoc cref="IOcrProvider.Name"/>
    public string Name { get; protected set; } = string.Empty;
}
