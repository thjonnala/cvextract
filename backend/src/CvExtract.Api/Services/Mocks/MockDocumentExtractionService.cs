using System.Text;

namespace CvExtract.Api.Services.Mocks;

/// <summary>
/// Deterministic stand-in for Document Intelligence so the app runs end-to-end without Azure.
/// Returns a canned CV-like text (and notes the original file name/size).
/// </summary>
public sealed class MockDocumentExtractionService(ILogger<MockDocumentExtractionService> logger)
    : IDocumentExtractionService
{
    public async Task<string> ExtractTextAsync(
        Stream fileStream,
        string fileName,
        CancellationToken cancellationToken = default)
    {
        // Drain the stream so behaviour (and timing) is closer to the real call.
        using var ms = new MemoryStream();
        await fileStream.CopyToAsync(ms, cancellationToken);
        logger.LogInformation(
            "[MOCK] Extracted text for '{FileName}' ({Bytes} bytes).", fileName, ms.Length);

        var sb = new StringBuilder();
        sb.AppendLine("Jane Candidate — Senior Software Engineer");
        sb.AppendLine("Summary: Full-stack engineer with 8 years building cloud web apps.");
        sb.AppendLine("Skills: React, TypeScript, C#, .NET, ASP.NET Core, Azure SQL, Entity Framework,");
        sb.AppendLine("REST APIs, CI/CD, Docker, unit testing, system design, team leadership.");
        sb.AppendLine("Experience:");
        sb.AppendLine("- Built React + .NET applications deployed to Azure.");
        sb.AppendLine("- Designed SQL schemas and EF Core data layers.");
        sb.AppendLine("- Mentored engineers and led cross-team architecture reviews.");
        sb.AppendLine($"(Mock extraction of file: {fileName})");

        return sb.ToString();
    }
}
