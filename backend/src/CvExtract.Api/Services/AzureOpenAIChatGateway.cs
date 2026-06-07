using System.ClientModel;
using Azure.AI.OpenAI;
using CvExtract.Api.Options;
using Microsoft.Extensions.Options;
using OpenAI.Chat;

namespace CvExtract.Api.Services;

/// <summary>
/// <see cref="IChatCompletionGateway"/> backed by Azure OpenAI. Forces JSON output via the
/// chat completion response-format so the model returns a parseable object.
/// </summary>
public sealed class AzureOpenAIChatGateway : IChatCompletionGateway
{
    private readonly ChatClient _chatClient;
    private readonly ILogger<AzureOpenAIChatGateway> _logger;

    public AzureOpenAIChatGateway(
        IOptions<AzureOpenAIOptions> options,
        ILogger<AzureOpenAIChatGateway> logger)
    {
        _logger = logger;
        var cfg = options.Value;

        if (string.IsNullOrWhiteSpace(cfg.Endpoint) ||
            string.IsNullOrWhiteSpace(cfg.ApiKey) ||
            string.IsNullOrWhiteSpace(cfg.DeploymentName))
        {
            throw new InvalidOperationException(
                "AzureOpenAI:Endpoint, ApiKey and DeploymentName must be configured " +
                "(or enable Features:UseMockServices for local runs).");
        }

        var azureClient = new AzureOpenAIClient(new Uri(cfg.Endpoint), new ApiKeyCredential(cfg.ApiKey));
        _chatClient = azureClient.GetChatClient(cfg.DeploymentName);
    }

    public async Task<string> GetJsonCompletionAsync(
        string systemPrompt,
        string userPrompt,
        CancellationToken cancellationToken = default)
    {
        var messages = new ChatMessage[]
        {
            new SystemChatMessage(systemPrompt),
            new UserChatMessage(userPrompt),
        };

        var options = new ChatCompletionOptions
        {
            // JSON mode: the model must emit a syntactically valid JSON object.
            ResponseFormat = ChatResponseFormat.CreateJsonObjectFormat(),
            Temperature = 0f,
        };

        ClientResult<ChatCompletion> result =
            await _chatClient.CompleteChatAsync(messages, options, cancellationToken);

        var completion = result.Value;
        var text = completion.Content.Count > 0 ? completion.Content[0].Text : string.Empty;

        _logger.LogInformation(
            "Azure OpenAI completion received ({Length} chars, finish reason {Reason}).",
            text.Length, completion.FinishReason);

        return text;
    }
}
