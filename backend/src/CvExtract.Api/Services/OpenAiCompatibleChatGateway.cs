using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using CvExtract.Api.Options;
using Microsoft.Extensions.Options;

namespace CvExtract.Api.Services;

/// <summary>
/// <see cref="IChatCompletionGateway"/> backed by any OpenAI-compatible chat completions
/// API (Groq, Ollama, OpenRouter, ...). Forces JSON output via <c>response_format</c>.
/// </summary>
public sealed class OpenAiCompatibleChatGateway : IChatCompletionGateway
{
    private readonly HttpClient _http;
    private readonly LlmOptions _options;
    private readonly ILogger<OpenAiCompatibleChatGateway> _logger;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    public OpenAiCompatibleChatGateway(
        HttpClient http,
        IOptions<LlmOptions> options,
        ILogger<OpenAiCompatibleChatGateway> logger)
    {
        _http = http;
        _options = options.Value;
        _logger = logger;

        if (string.IsNullOrWhiteSpace(_options.ApiKey))
        {
            throw new InvalidOperationException(
                "Llm:ApiKey must be configured (or enable Features:UseMockServices for local runs).");
        }

        _http.BaseAddress = new Uri(_options.Endpoint.TrimEnd('/') + "/");
        _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _options.ApiKey);
    }

    public async Task<string> GetJsonCompletionAsync(
        string systemPrompt,
        string userPrompt,
        CancellationToken cancellationToken = default)
    {
        var request = new ChatRequest
        {
            Model = _options.Model,
            Temperature = 0,
            ResponseFormat = new ResponseFormat { Type = "json_object" },
            Messages =
            [
                new ChatMessage { Role = "system", Content = systemPrompt },
                new ChatMessage { Role = "user", Content = userPrompt },
            ],
        };

        using var content = new StringContent(
            JsonSerializer.Serialize(request, JsonOptions), Encoding.UTF8, "application/json");

        using var response = await _http.PostAsync("chat/completions", content, cancellationToken);
        var body = await response.Content.ReadAsStringAsync(cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            _logger.LogError("LLM API returned {Status}: {Body}", (int)response.StatusCode, Truncate(body, 300));
            throw new HttpRequestException($"LLM API returned {(int)response.StatusCode}.");
        }

        var parsed = JsonSerializer.Deserialize<ChatResponse>(body, JsonOptions);
        var text = parsed?.Choices is { Count: > 0 } choices ? choices[0].Message?.Content ?? string.Empty : string.Empty;

        _logger.LogInformation("LLM completion received ({Length} chars, model {Model}).", text.Length, _options.Model);
        return text;
    }

    private static string Truncate(string value, int max) => value.Length <= max ? value : value[..max];

    // ---- Minimal OpenAI chat completions DTOs ----
    private sealed class ChatRequest
    {
        [JsonPropertyName("model")] public string Model { get; set; } = string.Empty;
        [JsonPropertyName("messages")] public List<ChatMessage> Messages { get; set; } = [];
        [JsonPropertyName("temperature")] public double Temperature { get; set; }
        [JsonPropertyName("response_format")] public ResponseFormat? ResponseFormat { get; set; }
    }

    private sealed class ResponseFormat
    {
        [JsonPropertyName("type")] public string Type { get; set; } = "json_object";
    }

    private sealed class ChatMessage
    {
        [JsonPropertyName("role")] public string Role { get; set; } = string.Empty;
        [JsonPropertyName("content")] public string Content { get; set; } = string.Empty;
    }

    private sealed class ChatResponse
    {
        [JsonPropertyName("choices")] public List<Choice>? Choices { get; set; }
    }

    private sealed class Choice
    {
        [JsonPropertyName("message")] public ChatMessage? Message { get; set; }
    }
}
