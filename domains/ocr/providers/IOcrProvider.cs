#nullable enable
using ocrapp.domains.document;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace ocrapp.domains.ocr.providers;

/// <summary>
/// Defines the operations contract for an OCR processing service
/// </summary>
public interface IOcrProvider
{
    /// <summary>
    /// The name of the OCR provider
    /// </summary>
    public string Name { get; }

    /// <summary>
    /// Processes OCR on a document for an OCR task (e.g. pdf, jpg(jpeg), png)
    /// </summary>
    /// <param name="taskId"></param>
    /// <param name="sourceDocument"></param>
    /// <param name="sourceStream"></param>
    /// <param name="processedStream"></param>
    /// <param name="cancellationToken"></param>
    /// <returns>true if task succeeded</returns>
    public Task ProcessAsync(int taskId, Document sourceDocument, Stream sourceStream, Stream processedStream, CancellationToken cancellationToken);
}
