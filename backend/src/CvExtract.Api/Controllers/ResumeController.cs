using CvExtract.Api.Models;
using CvExtract.Api.Options;
using CvExtract.Api.Repositories;
using CvExtract.Api.Services;
using CvExtract.Api.Validation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace CvExtract.Api.Controllers;

[ApiController]
[Route("api/resume")]
public sealed class ResumeController(
    IJobDescriptionRepository repository,
    IDocumentExtractionService extractionService,
    IScoringService scoringService,
    IOptions<FeatureOptions> featureOptions,
    ILogger<ResumeController> logger) : ControllerBase
{
    /// <summary>
    /// Validates the upload, extracts text via Document Intelligence, loads the job description,
    /// scores it with Azure OpenAI, and returns the structured result.
    /// </summary>
    [HttpPost("analyze")]
    [RequestSizeLimit(ResumeFileValidator.DefaultMaxBytes + 1024)]
    [ProducesResponseType(typeof(AnalyzeResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status422UnprocessableEntity)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status502BadGateway)]
    public async Task<ActionResult<AnalyzeResponseDto>> Analyze(
        [FromForm] string? roleKey,
        IFormFile? file,
        CancellationToken ct)
    {
        // 1. Validate role.
        if (string.IsNullOrWhiteSpace(roleKey))
        {
            return BadRequest(new ApiError("A roleKey is required."));
        }

        var role = await repository.GetByRoleKeyAsync(roleKey, ct);
        if (role is null)
        {
            return BadRequest(new ApiError($"Unknown role '{roleKey}'."));
        }

        // 2. Validate file (extension + MIME + size) BEFORE touching any Azure service.
        if (file is null)
        {
            return BadRequest(new ApiError("A CV file is required."));
        }

        var validation = ResumeFileValidator.Validate(file.FileName, file.ContentType, file.Length);
        if (!validation.IsValid)
        {
            return BadRequest(new ApiError(validation.ErrorMessage!));
        }

        // 3. Extract text.
        string cvText;
        try
        {
            await using var stream = file.OpenReadStream();
            cvText = await extractionService.ExtractTextAsync(stream, file.FileName, ct);
        }
        catch (DocumentExtractionException ex)
        {
            logger.LogWarning(ex, "Extraction failed for role '{RoleKey}'.", roleKey);
            return UnprocessableEntity(new ApiError("Could not extract text from the document.", ex.Message));
        }

        // 4. Score.
        try
        {
            var result = await scoringService.ScoreAsync(cvText, role.Description, role.RequiredSkills, ct);

            logger.LogInformation(
                "Analyzed CV for role '{RoleKey}': {Match}% (matched={Matched}, mock={Mock}).",
                roleKey, result.MatchPercentage, result.IsMatched, featureOptions.Value.UseMockServices);

            return Ok(new AnalyzeResponseDto
            {
                RoleKey = role.RoleKey,
                IsMatched = result.IsMatched,
                MatchPercentage = result.MatchPercentage,
                TopSkills = result.TopSkills.Select(s => new SkillScoreDto(s.Skill, s.Percentage)).ToList(),
                Summary = result.Summary,
            });
        }
        catch (ScoringException ex)
        {
            logger.LogError(ex, "Scoring failed for role '{RoleKey}'.", roleKey);
            return StatusCode(StatusCodes.Status502BadGateway,
                new ApiError("The scoring service is currently unavailable.", ex.Message));
        }
    }
}
