using CvExtract.Api.Options;
using CvExtract.Api.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using Xunit;

namespace CvExtract.Api.Tests;

public class ScoringServiceTests
{
    private const string Cv = "Experienced React and C# developer.";
    private const string Jd = "Full stack role.";
    private const string Skills = "React, C#";

    private static ScoringService CreateService(IChatCompletionGateway gateway, int threshold = 60) =>
        new(gateway, Microsoft.Extensions.Options.Options.Create(new ScoringOptions { MatchThreshold = threshold }), NullLogger<ScoringService>.Instance);

    private static IChatCompletionGateway GatewayReturning(string json)
    {
        var mock = new Mock<IChatCompletionGateway>();
        mock.Setup(g => g.GetJsonCompletionAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(json);
        return mock.Object;
    }

    [Fact]
    public async Task ScoreAsync_ParsesValidJson_AndMarksMatchedAboveThreshold()
    {
        const string json = """
        {
          "matchPercentage": 82,
          "topSkills": [
            { "skill": "React", "percentage": 92 },
            { "skill": "C#", "percentage": 85 },
            { "skill": "Azure SQL", "percentage": 70 },
            { "skill": "TypeScript", "percentage": 68 },
            { "skill": "ASP.NET Core", "percentage": 66 },
            { "skill": "Docker", "percentage": 60 },
            { "skill": "CI/CD", "percentage": 55 },
            { "skill": "REST APIs", "percentage": 52 },
            { "skill": "Unit testing", "percentage": 50 },
            { "skill": "Git", "percentage": 48 }
          ],
          "summary": "Strong full-stack alignment."
        }
        """;

        var result = await CreateService(GatewayReturning(json), threshold: 60)
            .ScoreAsync(Cv, Jd, Skills);

        Assert.Equal(82, result.MatchPercentage);
        Assert.True(result.IsMatched);
        Assert.Equal(10, result.TopSkills.Count);
        Assert.Equal("React", result.TopSkills[0].Skill);
        Assert.Equal(92, result.TopSkills[0].Percentage);
        Assert.Equal("Strong full-stack alignment.", result.Summary);
    }

    [Fact]
    public async Task ScoreAsync_BelowThreshold_IsNotMatched()
    {
        const string json = """
        { "matchPercentage": 40, "topSkills": [
          {"skill":"a","percentage":10},{"skill":"b","percentage":10},{"skill":"c","percentage":10}],
          "summary": "Weak." }
        """;

        var result = await CreateService(GatewayReturning(json), threshold: 60).ScoreAsync(Cv, Jd, Skills);

        Assert.False(result.IsMatched);
        Assert.Equal(40, result.MatchPercentage);
    }

    [Fact]
    public async Task ScoreAsync_RespectsConfiguredThreshold()
    {
        const string json = """
        { "matchPercentage": 55, "topSkills": [
          {"skill":"a","percentage":50},{"skill":"b","percentage":50},{"skill":"c","percentage":50}],
          "summary": "Borderline." }
        """;

        // Same response, two thresholds, opposite verdicts.
        var matched = await CreateService(GatewayReturning(json), threshold: 50).ScoreAsync(Cv, Jd, Skills);
        var notMatched = await CreateService(GatewayReturning(json), threshold: 60).ScoreAsync(Cv, Jd, Skills);

        Assert.True(matched.IsMatched);
        Assert.False(notMatched.IsMatched);
    }

    [Fact]
    public async Task ScoreAsync_ClampsOutOfRangeValues()
    {
        const string json = """
        { "matchPercentage": 150, "topSkills": [
          {"skill":"a","percentage":120},{"skill":"b","percentage":-5},{"skill":"c","percentage":50}],
          "summary": "Out of range." }
        """;

        var result = await CreateService(GatewayReturning(json)).ScoreAsync(Cv, Jd, Skills);

        Assert.Equal(100, result.MatchPercentage);
        Assert.Equal(100, result.TopSkills[0].Percentage);
        Assert.Equal(0, result.TopSkills[1].Percentage);
    }

    [Fact]
    public async Task ScoreAsync_KeepsFewerThanTenSkillsAsIs()
    {
        const string json = """
        { "matchPercentage": 70, "topSkills": [ {"skill":"React","percentage":90} ], "summary": "One skill." }
        """;

        var result = await CreateService(GatewayReturning(json)).ScoreAsync(Cv, Jd, Skills);

        var only = Assert.Single(result.TopSkills);
        Assert.Equal("React", only.Skill);
    }

    [Fact]
    public async Task ScoreAsync_CapsAtTenSkills()
    {
        var entries = string.Join(",", Enumerable.Range(1, 15).Select(i => $"{{\"skill\":\"s{i}\",\"percentage\":50}}"));
        var json = $$"""
        { "matchPercentage": 70, "topSkills": [{{entries}}], "summary": "Many skills." }
        """;

        var result = await CreateService(GatewayReturning(json)).ScoreAsync(Cv, Jd, Skills);

        Assert.Equal(10, result.TopSkills.Count);
    }

    [Fact]
    public async Task ScoreAsync_NoSkills_PadsWithSinglePlaceholder()
    {
        const string json = """
        { "matchPercentage": 70, "topSkills": [], "summary": "No skills." }
        """;

        var result = await CreateService(GatewayReturning(json)).ScoreAsync(Cv, Jd, Skills);

        var placeholder = Assert.Single(result.TopSkills);
        Assert.Equal("N/A", placeholder.Skill);
    }

    [Fact]
    public async Task ScoreAsync_ExtractsJsonWrappedInProseOrCodeFence()
    {
        const string json = """
        Sure! Here is the result:
        ```json
        { "matchPercentage": 65, "topSkills": [
          {"skill":"a","percentage":60},{"skill":"b","percentage":60},{"skill":"c","percentage":60}],
          "summary": "Wrapped." }
        ```
        """;

        var result = await CreateService(GatewayReturning(json)).ScoreAsync(Cv, Jd, Skills);

        Assert.Equal(65, result.MatchPercentage);
        Assert.True(result.IsMatched);
    }

    [Fact]
    public async Task ScoreAsync_MalformedJson_ThrowsScoringException()
    {
        var service = CreateService(GatewayReturning("this is not json at all"));

        await Assert.ThrowsAsync<ScoringException>(() => service.ScoreAsync(Cv, Jd, Skills));
    }

    [Fact]
    public async Task ScoreAsync_EmptyCv_ThrowsScoringException()
    {
        var service = CreateService(GatewayReturning("{}"));

        await Assert.ThrowsAsync<ScoringException>(() => service.ScoreAsync("   ", Jd, Skills));
    }

    [Fact]
    public async Task ScoreAsync_GatewayFailure_WrappedInScoringException()
    {
        var mock = new Mock<IChatCompletionGateway>();
        mock.Setup(g => g.GetJsonCompletionAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("network down"));

        var service = CreateService(mock.Object);

        var ex = await Assert.ThrowsAsync<ScoringException>(() => service.ScoreAsync(Cv, Jd, Skills));
        Assert.IsType<HttpRequestException>(ex.InnerException);
    }
}
