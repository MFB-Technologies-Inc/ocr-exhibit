#nullable enable

namespace ocrapp.domains.ocr.providers;

/// <summary>
/// Configuration settings for OCR provider
/// </summary>
/// <remarks>
/// YOUR_OCR_PROVIDER_HERE
///
/// Add configuration properties for your OCR engine. Common settings include:
///
/// For local OCR engines (Tesseract, etc.):
/// - Model/language file paths
/// - DPI settings
/// - Language configuration
///
/// For cloud OCR services (Azure, AWS, Google):
/// - API endpoints
/// - Region settings
/// - Credential references (use secure configuration)
///
/// For commercial SDKs:
/// - License key (configure via environment variables or secure vault)
/// - Feature flags
///
/// Configuration Precedence (recommended):
/// 1. Environment variables (highest priority, good for secrets)
/// 2. appsettings.{Environment}.json
/// 3. appsettings.json (base settings)
/// </remarks>
public class OcrProviderSettings
{
    /// <summary>
    /// Path to OCR language/model files (for local OCR engines like Tesseract)
    /// </summary>
    /// <example>"/app/tessdata" or "C:\OCR\Models"</example>
    public string? ModelPath { get; set; }

    /// <summary>
    /// OCR language model identifier
    /// </summary>
    /// <example>"eng" for English only, "eng+spa+fra" for multiple languages</example>
    public string OcrLanguageModel { get; set; } = "eng";

    /// <summary>
    /// DPI resolution for OCR processing
    /// Higher values improve accuracy but increase processing time
    /// </summary>
    /// <example>300 (standard), 600 (high quality)</example>
    public int OcrDPI { get; set; } = 300;

    /// <summary>
    /// Timeout in seconds for OCR processing per page
    /// </summary>
    public int PageTimeoutSeconds { get; set; } = 60;

    // YOUR_LICENSE_KEY_HERE
    // If using a commercial OCR SDK, add your license key property here.
    // IMPORTANT: Load license keys from environment variables or a secure vault,
    // never commit them to source control.
    //
    // Example:
    // public string? LicenseKey { get; set; }
    //
    // Configuration in appsettings.json:
    // "OcrProviderSettings": {
    //     "LicenseKey": "" // Leave empty, load from environment variable
    // }
    //
    // Load from environment in Startup:
    // services.PostConfigure<OcrProviderSettings>(options =>
    // {
    //     var envLicenseKey = Environment.GetEnvironmentVariable("OCR_LICENSE_KEY");
    //     if (!string.IsNullOrEmpty(envLicenseKey))
    //         options.LicenseKey = envLicenseKey;
    // });
}
