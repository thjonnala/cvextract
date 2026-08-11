using System.Text.Json;
using System.Text.Json.Serialization;
using CvExtract.Api.Options;
using Microsoft.Extensions.Options;

namespace CvExtract.Api.Services;

/// <summary>
/// Builds the scoring prompt, delegates the completion to an <see cref="IChatCompletionGateway"/>,
/// then parses and validates the structured JSON result. All prompt/parse/threshold logic lives
/// here (and is unit tested with a mocked gateway).
/// </summary>
public sealed class ScoringService(
    IChatCompletionGateway gateway,
    IOptions<ScoringOptions> scoringOptions,
    ILogger<ScoringService> logger) : IScoringService
{
    private readonly int _threshold = scoringOptions.Value.MatchThreshold;

    // Keep CV text bounded so we don't blow the model context with very large resumes.
    private const int MaxCvChars = 24_000;

    // How many top skills we ask the model for and surface to the caller.
    private const int TopSkillCount = 10;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
    };

    public async Task<ScoringResult> ScoreAsync(
        string cvText,
        string jobDescription,
        string requiredSkills,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(cvText))
        {
            throw new ScoringException("CV text was empty; nothing to score.");
        }

        var systemPrompt = BuildSystemPrompt();
        var userPrompt = BuildUserPrompt(Truncate(cvText, MaxCvChars), jobDescription, requiredSkills);

        string raw;
        try
        {
            raw = await gateway.GetJsonCompletionAsync(systemPrompt, userPrompt, cancellationToken);
        }
        catch (Exception ex) when (ex is not ScoringException)
        {
            logger.LogError(ex, "Chat completion call failed.");
            throw new ScoringException("The scoring model could not be reached.", ex);
        }

        var parsed = ParseResponse(raw);
        return Normalize(parsed);
    }

    private static string BuildSystemPrompt() =>
        """
        You are an expert technical recruiter that scores how well a candidate's CV matches a role.
        Compare the CV against the job description and the required skills.
        Respond with ONLY a JSON object that matches this exact shape and nothing else:
        {
          "matchPercentage": <integer 0-100>,
          "topSkills": [
            { "skill": "<string>", "percentage": <integer 0-100> }
          ],
          "summary": "<one concise sentence describing the match, including key gaps>"
        }
        Rules:
        - "matchPercentage" is your overall 0-100 assessment of fit for the role.
        - "topSkills" must contain EXACTLY ten skills the candidate demonstrates that are most
          relevant to the role, each with a 0-100 confidence percentage. Order by percentage desc.
          If the CV shows fewer than ten relevant skills, list every one you can support and stop.
        - "summary" is a single sentence (no line breaks).
        - Do not include markdown, code fences, comments, or any text outside the JSON object.
        """;

    private static string BuildUserPrompt(string cvText, string jobDescription, string requiredSkills) =>
        $"""
        JOB DESCRIPTION:
        {jobDescription}

        REQUIRED SKILLS:
        {requiredSkills}

        CANDIDATE CV TEXT:
        {cvText}
        """;

    private ModelResponse ParseResponse(string raw)
    {
        var json = ExtractJsonObject(raw);
        if (json is null)
        {
            logger.LogWarning("Scoring model returned no JSON object.");
            throw new ScoringException("The scoring model returned a malformed response.");
        }

        try
        {
            var result = JsonSerializer.Deserialize<ModelResponse>(json, JsonOptions);
            if (result is null)
            {
                throw new ScoringException("The scoring model returned an empty result.");
            }

            return result;
        }
        catch (JsonException ex)
        {
            logger.LogWarning(ex, "Failed to parse scoring model JSON.");
            throw new ScoringException("The scoring model returned invalid JSON.", ex);
        }
    }

    /// <summary>
    /// Tolerates a model that wraps JSON in prose or code fences by extracting the outermost
    /// <c>{ ... }</c> object.
    /// </summary>
    private static string? ExtractJsonObject(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return null;
        }

        var start = raw.IndexOf('{');
        var end = raw.LastIndexOf('}');
        if (start < 0 || end <= start)
        {
            return null;
        }

        return raw[start..(end + 1)];
    }

    /// <summary>Clamps values to valid ranges and applies the configured match threshold.</summary>
    private ScoringResult Normalize(ModelResponse model)
    {
        var matchPercentage = Math.Clamp(model.MatchPercentage, 0, 100);

        var skills = (model.TopSkills ?? [])
            .Where(s => !string.IsNullOrWhiteSpace(s.Skill))
            .Select(s => new SkillScore(s.Skill!.Trim(), Math.Clamp(s.Percentage, 0, 100)))
            .Take(TopSkillCount)
            .ToList();

        // A CV may genuinely support fewer than TopSkillCount skills; only pad when the model
        // returned nothing at all, so the caller always has something to render.
        if (skills.Count == 0)
        {
            skills.Add(new SkillScore("N/A", 0));
        }

        var isMatched = matchPercentage >= _threshold;
        var summary = string.IsNullOrWhiteSpace(model.Summary)
            ? "No summary was provided by the model."
            : model.Summary.Trim();

        return new ScoringResult(matchPercentage, isMatched, skills, summary);
    }

    private static string Truncate(string value, int maxChars) =>
        value.Length <= maxChars ? value : value[..maxChars];

    /// <summary>Raw deserialization target for the model output.</summary>
    private sealed class ModelResponse
    {
        [JsonPropertyName("matchPercentage")]
        public int MatchPercentage { get; set; }

        [JsonPropertyName("topSkills")]
        public List<ModelSkill>? TopSkills { get; set; }

        [JsonPropertyName("summary")]
        public string? Summary { get; set; }
    }

    private sealed class ModelSkill
    {
        [JsonPropertyName("skill")]
        public string? Skill { get; set; }

        [JsonPropertyName("percentage")]
        public int Percentage { get; set; }
    }
}
