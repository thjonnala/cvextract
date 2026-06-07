namespace CvExtract.Api.Services;

/// <summary>Extracts plain text from an uploaded CV (PDF/DOCX) stream.</summary>
public interface IDocumentExtractionService
{
    /// <summary>
    /// Returns the full extracted text. Throws <see cref="DocumentExtractionException"/>
    /// when the document cannot be read.
    /// </summary>
    Task<string> ExtractTextAsync(Stream fileStream, string fileName, CancellationToken cancellationToken = default);
}

/// <summary>Raised when text extraction fails (maps to HTTP 422).</summary>
public sealed class DocumentExtractionException(string message, Exception? inner = null)
    : Exception(message, inner);
