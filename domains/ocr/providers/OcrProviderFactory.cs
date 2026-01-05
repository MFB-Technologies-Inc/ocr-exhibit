#nullable enable
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;

namespace ocrapp.domains.ocr.providers;

/// <summary>
/// Factory for creating OCR provider instances at runtime
/// </summary>
/// <remarks>
/// YOUR_OCR_PROVIDER_HERE
///
/// This factory uses the service locator pattern to resolve IOcrProvider implementations
/// registered in the DI container. Add your provider mappings to the _mappings dictionary.
///
/// Implementation steps:
/// 1. Create your IOcrProvider implementation class
/// 2. Register it in your DI container (e.g., services.AddTransient&lt;YourOcrProvider&gt;())
/// 3. Add the mapping from OcrProviderType enum to your provider type below
/// </remarks>
public class OcrProviderFactory(IServiceProvider serviceProvider) : IOcrProviderFactory
{
    private readonly IServiceProvider _sp = serviceProvider;

    /// <summary>
    /// Provider type mappings - add your OCR providers here
    /// </summary>
    /// <remarks>
    /// YOUR_OCR_PROVIDER_HERE
    ///
    /// Example mappings:
    /// { OcrProviderType.Default, typeof(TesseractOcrProvider) }
    /// { OcrProviderType.Secondary, typeof(AzureOcrProvider) }
    /// </remarks>
    private readonly Dictionary<OcrProviderType, Type> _mappings = new()
    {
        // YOUR_OCR_PROVIDER_HERE
        // Add your provider mappings here, for example:
        // { OcrProviderType.Default, typeof(YourOcrProvider) }
    };

    /// <summary>
    /// Creates and returns an instance of the mapped OCR provider
    /// </summary>
    /// <param name="providerType">The type of provider to create</param>
    /// <returns>An IOcrProvider instance, or null if the provider type is not mapped</returns>
    /// <remarks>
    /// YOUR_OCR_PROVIDER_HERE
    ///
    /// The provider is resolved from the DI container using IServiceProvider.
    /// Ensure your provider is registered in the container before calling this method.
    /// </remarks>
    public IOcrProvider? CreateProvider(OcrProviderType providerType)
    {
        // YOUR_OCR_PROVIDER_HERE
        // Uncomment and modify once you've added your provider mappings:
        //
        // if (_mappings.TryGetValue(providerType, out var providerClass) &&
        //     _sp.GetRequiredService(providerClass) is IOcrProvider provider)
        // {
        //     return provider;
        // }

        // Stub implementation - throws until you implement your provider
        throw new NotImplementedException(
            "OCR provider not configured. " +
            "Add your IOcrProvider implementation to the _mappings dictionary and register it in the DI container.");
    }
}
