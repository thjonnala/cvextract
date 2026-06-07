using System.Text.Json.Serialization;

namespace CvExtract.Api.Models;

/// <summary>Lightweight role item for rendering the radio-button list.</summary>
public sealed record JobDescriptionSummaryDto(string RoleKey, string RoleDisplayName);

/// <summary>Full job description returned when a role is selected.</summary>
public sealed record JobDescriptionDto(
    string RoleKey,
    string RoleDisplayName,
    string Description,
    IReadOnlyList<string> RequiredSkills);

/// <summary>A single scored skill, e.g. React — 92%.</summary>
public sealed record SkillScoreDto(
    [property: JsonPropertyName("skill")] string Skill,
    [property: JsonPropertyName("percentage")] int Percentage);

/// <summary>The structured result returned by <c>POST /api/resume/analyze</c>.</summary>
public sealed record AnalyzeResponseDto
{
    [JsonPropertyName("roleKey")]
    public string RoleKey { get; init; } = string.Empty;

    [JsonPropertyName("isMatched")]
    public bool IsMatched { get; init; }

    [JsonPropertyName("matchPercentage")]
    public int MatchPercentage { get; init; }

    [JsonPropertyName("topSkills")]
    public IReadOnlyList<SkillScoreDto> TopSkills { get; init; } = [];

    [JsonPropertyName("summary")]
    public string Summary { get; init; } = string.Empty;
}

/// <summary>Standard error body so the frontend can show a consistent message.</summary>
public sealed record ApiError(string Message, string? Detail = null);
