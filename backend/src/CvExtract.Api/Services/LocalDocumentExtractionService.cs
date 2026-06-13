using System.Text;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using UglyToad.PdfPig;

namespace CvExtract.Api.Services;

/// <summary>
/// Extracts text from PDF/DOCX entirely in-process using open-source libraries
/// (PdfPig for PDF, the OpenXML SDK for DOCX). No external service or API key.
/// </summary>
public sealed class LocalDocumentExtractionService(ILogger<LocalDocumentExtractionService> logger)
    : IDocumentExtractionService
{
    public async Task<string> ExtractTextAsync(
        Stream fileStream,
        string fileName,
        CancellationToken cancellationToken = default)
    {
        // Buffer to a seekable MemoryStream — uploaded streams aren't always seekable,
        // and both PdfPig and the OpenXML SDK need random access.
        using var buffer = new MemoryStream();
        await fileStream.CopyToAsync(buffer, cancellationToken);
        buffer.Position = 0;

        var extension = Path.GetExtension(fileName).ToLowerInvariant();
        try
        {
            var text = extension switch
            {
                ".pdf" => ExtractFromPdf(buffer),
                ".docx" => ExtractFromDocx(buffer),
                _ => throw new DocumentExtractionException($"Unsupported file type '{extension}'."),
            };

            if (string.IsNullOrWhiteSpace(text))
            {
                throw new DocumentExtractionException("No readable text was found in the document.");
            }

            logger.LogInformation("Extracted {Length} chars from '{FileName}'.", text.Length, fileName);
            return text;
        }
        catch (DocumentExtractionException)
        {
            throw;
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Failed to extract text from '{FileName}'.", fileName);
            throw new DocumentExtractionException("The document could not be read or is corrupt.", ex);
        }
    }

    private static string ExtractFromPdf(Stream stream)
    {
        using var document = PdfDocument.Open(stream);
        var sb = new StringBuilder();
        foreach (var page in document.GetPages())
        {
            // GetWords() segments words so they don't run together (unlike page.Text).
            var words = page.GetWords().Select(w => w.Text);
            sb.AppendLine(string.Join(' ', words));
        }
        return sb.ToString();
    }

    private static string ExtractFromDocx(Stream stream)
    {
        using var word = WordprocessingDocument.Open(stream, isEditable: false);
        var body = word.MainDocumentPart?.Document?.Body;
        if (body is null)
        {
            return string.Empty;
        }

        // Join paragraphs with newlines so the LLM sees document structure.
        var paragraphs = body.Descendants<Paragraph>().Select(p => p.InnerText);
        return string.Join("\n", paragraphs.Where(p => !string.IsNullOrWhiteSpace(p)));
    }
}
