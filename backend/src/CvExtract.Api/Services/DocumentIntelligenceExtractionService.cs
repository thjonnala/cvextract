using Azure;
using Azure.AI.DocumentIntelligence;
using CvExtract.Api.Options;
using Microsoft.Extensions.Options;

namespace CvExtract.Api.Services;

/// <summary>
/// <see cref="IDocumentExtractionService"/> backed by Azure AI Document Intelligence
/// (prebuilt-read / prebuilt-layout) to pull raw text from a PDF or DOCX.
/// </summary>
public sealed class DocumentIntelligenceExtractionService : IDocumentExtractionService
{
    private readonly DocumentIntelligenceClient _client;
    private readonly string _modelId;
    private readonly ILogger<DocumentIntelligenceExtractionService> _logger;

    public DocumentIntelligenceExtractionService(
        IOptions<DocumentIntelligenceOptions> options,
        ILogger<DocumentIntelligenceExtractionService> logger)
    {
        _logger = logger;
        var cfg = options.Value;

        if (string.IsNullOrWhiteSpace(cfg.Endpoint) || string.IsNullOrWhiteSpace(cfg.ApiKey))
        {
            throw new InvalidOperationException(
                "DocumentIntelligence:Endpoint and ApiKey must be configured " +
                "(or enable Features:UseMockServices for local runs).");
        }

        _modelId = string.IsNullOrWhiteSpace(cfg.ModelId) ? "prebuilt-read" : cfg.ModelId;
        _client = new DocumentIntelligenceClient(new Uri(cfg.Endpoint), new AzureKeyCredential(cfg.ApiKey));
    }

    public async Task<string> ExtractTextAsync(
        Stream fileStream,
        string fileName,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var content = await BinaryData.FromStreamAsync(fileStream, cancellationToken);
            var analyzeOptions = new AnalyzeDocumentOptions(_modelId, content);

            Operation<AnalyzeResult> operation = await _client.AnalyzeDocumentAsync(
                WaitUntil.Completed, analyzeOptions, cancellationToken);

            var text = operation.Value.Content ?? string.Empty;

            _logger.LogInformation(
                "Extracted {Length} chars from '{FileName}' using model '{ModelId}'.",
                text.Length, fileName, _modelId);

            if (string.IsNullOrWhiteSpace(text))
            {
                throw new DocumentExtractionException("No readable text was found in the document.");
            }

            return text;
        }
        catch (RequestFailedException ex)
        {
            _logger.LogError(ex, "Document Intelligence request failed for '{FileName}'.", fileName);
            throw new DocumentExtractionException("Document Intelligence could not process the file.", ex);
        }
    }
}
