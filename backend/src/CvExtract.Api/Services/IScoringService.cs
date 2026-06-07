namespace CvExtract.Api.Services;

/// <summary>A single scored skill produced by the model.</summary>
public sealed record SkillScore(string Skill, int Percentage);

/// <summary>The structured scoring result for a CV against a role.</summary>
public sealed record ScoringResult(
    int MatchPercentage,
    bool IsMatched,
    IReadOnlyList<SkillScore> TopSkills,
    string Summary);

/// <summary>Scores CV text against a job description using an LLM.</summary>
public interface IScoringService
{
    /// <summary>
    /// Compares <paramref name="cvText"/> with the job description and required skills and
    /// returns a structured match result. Throws <see cref="ScoringException"/> on upstream
    /// or parsing failure.
    /// </summary>
    Task<ScoringResult> ScoreAsync(
        string cvText,
        string jobDescription,
        string requiredSkills,
        CancellationToken cancellationToken = default);
}

/// <summary>Raised when scoring fails (maps to HTTP 502).</summary>
public sealed class ScoringException(string message, Exception? inner = null)
    : Exception(message, inner);

/// <summary>
/// Thin abstraction over the chat completion call so the scoring/parsing logic can be unit
/// tested without a live Azure OpenAI client.
/// </summary>
public interface IChatCompletionGateway
{
    /// <summary>Sends the prompts and returns the model's raw response text (expected to be JSON).</summary>
    Task<string> GetJsonCompletionAsync(
        string systemPrompt,
        string userPrompt,
        CancellationToken cancellationToken = default);
}
