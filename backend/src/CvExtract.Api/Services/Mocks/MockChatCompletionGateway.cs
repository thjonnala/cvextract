using System.Text.Json;

namespace CvExtract.Api.Services.Mocks;

/// <summary>
/// Deterministic stand-in for Azure OpenAI. It does a naive keyword-overlap between the
/// required skills and the CV text (both embedded in the user prompt by
/// <see cref="ScoringService"/>) and returns the same JSON shape the real model would,
/// so the real parsing/threshold path is still exercised.
/// </summary>
public sealed class MockChatCompletionGateway(ILogger<MockChatCompletionGateway> logger)
    : IChatCompletionGateway
{
    // Mirrors ScoringService.TopSkillCount so the mock returns the same shape as the real model.
    private const int TopSkillCount = 10;

    public Task<string> GetJsonCompletionAsync(
        string systemPrompt,
        string userPrompt,
        CancellationToken cancellationToken = default)
    {
        var requiredSkills = SliceBetween(userPrompt, "REQUIRED SKILLS:", "CANDIDATE CV TEXT:");
        var cvText = SliceAfter(userPrompt, "CANDIDATE CV TEXT:");

        var skills = requiredSkills
            .Split([',', '\n', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var cvLower = cvText.ToLowerInvariant();
        var scored = skills
            .Select(s => new
            {
                Skill = s,
                // Present skills get a high confidence, absent ones a low one.
                Percentage = cvLower.Contains(s.ToLowerInvariant()) ? 80 + (s.Length % 16) : 25 + (s.Length % 20),
            })
            .OrderByDescending(s => s.Percentage)
            .ToList();

        var matched = scored.Count(s => s.Percentage >= 60);
        var matchPercentage = skills.Count == 0
            ? 50
            : (int)Math.Round(100.0 * matched / skills.Count);

        var topSkills = scored
            .Take(TopSkillCount)
            .Select(s => new { skill = s.Skill, percentage = s.Percentage })
            .ToList();
        if (topSkills.Count == 0)
        {
            topSkills.Add(new { skill = "General Software Engineering", percentage = 60 });
        }

        var payload = new
        {
            matchPercentage,
            topSkills,
            summary =
                $"[MOCK] Candidate matches {matched} of {skills.Count} required skills; " +
                "strongest in the listed top skills, with some gaps elsewhere.",
        };

        var json = JsonSerializer.Serialize(payload);
        logger.LogInformation("[MOCK] Generated scoring JSON ({Percentage}% match).", matchPercentage);
        return Task.FromResult(json);
    }

    private static string SliceBetween(string source, string start, string end)
    {
        var s = source.IndexOf(start, StringComparison.OrdinalIgnoreCase);
        if (s < 0) return string.Empty;
        s += start.Length;
        var e = source.IndexOf(end, s, StringComparison.OrdinalIgnoreCase);
        return (e < 0 ? source[s..] : source[s..e]).Trim();
    }

    private static string SliceAfter(string source, string marker)
    {
        var s = source.IndexOf(marker, StringComparison.OrdinalIgnoreCase);
        return s < 0 ? string.Empty : source[(s + marker.Length)..].Trim();
    }
}
