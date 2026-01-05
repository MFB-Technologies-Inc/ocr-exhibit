#nullable enable

namespace ocrapp.domains.ocr.providers;

/// <summary>
/// Enumeration of available OCR provider types
/// </summary>
/// <remarks>
/// YOUR_OCR_PROVIDER_HERE
///
/// Add your OCR providers to this enum. Example providers:
/// - Tesseract (open source, local processing)
/// - Azure Computer Vision OCR (cloud-based)
/// - AWS Textract (cloud-based)
/// - Google Cloud Vision (cloud-based)
/// - ABBYY FineReader (commercial, local or cloud)
///
/// The factory pattern allows runtime selection of providers based on configuration
/// or per-request requirements.
/// </remarks>
public enum OcrProviderType
{
    /// <summary>
    /// No provider configured
    /// </summary>
    None = 0,

    /// <summary>
    /// Default OCR provider
    /// YOUR_OCR_PROVIDER_HERE - Replace with your primary OCR engine
    /// </summary>
    Default = 1,

    /// <summary>
    /// Secondary OCR provider (optional - for fallback scenarios)
    /// YOUR_OCR_PROVIDER_HERE - Replace with your fallback OCR engine
    /// </summary>
    Secondary = 2
}
