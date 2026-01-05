#nullable enable

namespace ocrapp.domains.ocr.providers;

/// <summary>
/// Contract for an IOcrProvider Factory
/// </summary>
public interface IOcrProviderFactory
{
    /// <summary>
    /// Returns and instance of the mapped OCR provider
    /// </summary>
    /// <param name="providerType"></param>
    /// <returns></returns>
    public IOcrProvider? CreateProvider(OcrProviderType providerType);
}
