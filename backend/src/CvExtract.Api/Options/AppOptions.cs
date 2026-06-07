namespace CvExtract.Api.Options;

/// <summary>Strongly-typed configuration sections. Bound from appsettings / env / user-secrets.</summary>
public sealed class DatabaseOptions
{
    public const string SectionName = "Database";

    /// <summary>"SqlServer" (Azure SQL) or "InMemory" (zero-setup local run).</summary>
    public string Provider { get; set; } = "InMemory";
}

public sealed class AzureSqlOptions
{
    public const string SectionName = "AzureSql";

    public string ConnectionString { get; set; } = string.Empty;
}

public sealed class DocumentIntelligenceOptions
{
    public const string SectionName = "DocumentIntelligence";

    public string Endpoint { get; set; } = string.Empty;
    public string ApiKey { get; set; } = string.Empty;

    /// <summary>Prebuilt model id used for text extraction.</summary>
    public string ModelId { get; set; } = "prebuilt-read";
}

public sealed class AzureOpenAIOptions
{
    public const string SectionName = "AzureOpenAI";

    public string Endpoint { get; set; } = string.Empty;
    public string ApiKey { get; set; } = string.Empty;

    /// <summary>The chat deployment name, e.g. a GPT-5.4-mini deployment.</summary>
    public string DeploymentName { get; set; } = string.Empty;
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
    /// When true, the app uses in-process mocks for Document Intelligence and Azure OpenAI
    /// so it runs end-to-end without live Azure credentials.
    /// </summary>
    public bool UseMockServices { get; set; } = true;
}

public sealed class CorsOptions
{
    public const string SectionName = "Cors";

    public string[] AllowedOrigins { get; set; } = [];
}
