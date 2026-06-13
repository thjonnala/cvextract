namespace CvExtract.Api.Options;

/// <summary>Strongly-typed configuration sections. Bound from appsettings / env / user-secrets.</summary>
public sealed class DatabaseOptions
{
    public const string SectionName = "Database";

    /// <summary>"Postgres" (PostgreSQL) or "InMemory" (zero-setup local run).</summary>
    public string Provider { get; set; } = "InMemory";

    /// <summary>
    /// PostgreSQL connection string. Accepts either Npgsql key/value form
    /// (Host=...;Username=...;Password=...;Database=...) or a postgres:// URL
    /// (as provided by Render/Supabase/Neon) — the URL is converted at startup.
    /// </summary>
    public string ConnectionString { get; set; } = string.Empty;
}

/// <summary>
/// Settings for an OpenAI-compatible chat completions API used for scoring.
/// Defaults target Groq (free, runs open models such as Llama). Also works with
/// Ollama, OpenRouter, etc. by changing the endpoint.
/// </summary>
public sealed class LlmOptions
{
    public const string SectionName = "Llm";

    /// <summary>Base URL of the OpenAI-compatible API, e.g. https://api.groq.com/openai/v1</summary>
    public string Endpoint { get; set; } = "https://api.groq.com/openai/v1";

    /// <summary>API key/token for the provider.</summary>
    public string ApiKey { get; set; } = string.Empty;

    /// <summary>Model id, e.g. "llama-3.3-70b-versatile".</summary>
    public string Model { get; set; } = "llama-3.3-70b-versatile";
}

public sealed class ScoringOptions
{
    public const string SectionName = "Scoring";

    /// <summary>Minimum match percentage (0-100) for <c>isMatched</c> to be true.</summary>
    public int MatchThreshold { get; set; } = 60;
}

public sealed class FeatureOptions
{
    public const string SectionName = "Features";

    /// <summary>
    /// When true, the app uses an in-process mock for the LLM scoring call so it runs
    /// end-to-end without any API key. Document extraction is always local (no service).
    /// </summary>
    public bool UseMockServices { get; set; } = true;
}

public sealed class CorsOptions
{
    public const string SectionName = "Cors";

    public string[] AllowedOrigins { get; set; } = [];
}
