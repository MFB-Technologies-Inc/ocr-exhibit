#nullable enable
using ocrapp.domains.ocr.providers;
using System.Collections.Generic;

namespace ocrapp.domains.ocr.background_service;

/// <summary>
/// Configuration settings for OCR services
/// </summary>
public class OcrServiceSettings
{
    /// <summary>
    /// Enables the OCR service feature when true
    /// </summary>
    public bool EnableOcrService { get; set; } = false;

    /// <summary>
    /// The number of times OCR will attempt to process a document on failure (i.e. all providers are unavailable or otherwise fail to be processed)
    /// </summary>
    public int MaxOcrRetryAttempts { get; set; } = 3;

    /// <summary>
    /// The initial delay between retry processing attempts in ms
    /// </summary>
    public int RetryDelay { get; set; } = 1000;

    /// <summary>
    /// Indicates if the OcrBackgroundService should run as it's own standalone app (true) or as a background process in the ocrapp.api.web app (false)
    /// </summary>
    public bool EnableOcrBackgroundService { get; set; } = true;

    /// <summary>
    /// Indicates if prior OCR files and records should be overwriten or retained when reprocessing OCR on a document (default to true - overwrite)
    /// </summary>
    public bool OverwriteOcrDocuments { get; set; } = true;

    /// <summary>
    /// List of OCR service providers
    /// </summary>
    public IEnumerable<OcrProviderType> OcrProviders { get; set; } = [];
}