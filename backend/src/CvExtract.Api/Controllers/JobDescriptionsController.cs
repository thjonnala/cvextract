using CvExtract.Api.Entities;
using CvExtract.Api.Models;
using CvExtract.Api.Repositories;
using Microsoft.AspNetCore.Mvc;

namespace CvExtract.Api.Controllers;

[ApiController]
[Route("api/job-descriptions")]
public sealed class JobDescriptionsController(
    IJobDescriptionRepository repository,
    ILogger<JobDescriptionsController> logger) : ControllerBase
{
    /// <summary>Returns all roles (key + display name) for rendering the radio buttons.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<JobDescriptionSummaryDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<JobDescriptionSummaryDto>>> GetAll(CancellationToken ct)
    {
        var roles = await repository.GetAllAsync(ct);
        var result = roles
            .Select(r => new JobDescriptionSummaryDto(r.RoleKey, r.RoleDisplayName))
            .ToList();
        return Ok(result);
    }

    /// <summary>Returns the full job description for a single role.</summary>
    [HttpGet("{roleKey}")]
    [ProducesResponseType(typeof(JobDescriptionDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<JobDescriptionDto>> GetByRoleKey(string roleKey, CancellationToken ct)
    {
        var role = await repository.GetByRoleKeyAsync(roleKey, ct);
        if (role is null)
        {
            logger.LogInformation("Job description not found for role '{RoleKey}'.", roleKey);
            return NotFound(new ApiError($"No job description found for role '{roleKey}'."));
        }

        return Ok(ToDto(role));
    }

    private static JobDescriptionDto ToDto(JobDescription role) => new(
        role.RoleKey,
        role.RoleDisplayName,
        role.Description,
        SplitSkills(role.RequiredSkills));

    /// <summary>Splits the stored skills (comma or JSON-array string) into a clean list.</summary>
    private static IReadOnlyList<string> SplitSkills(string requiredSkills)
    {
        if (string.IsNullOrWhiteSpace(requiredSkills))
        {
            return [];
        }

        return requiredSkills
            .Trim()
            .Trim('[', ']')
            .Split([',', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(s => s.Trim('"', '\''))
            .Where(s => s.Length > 0)
            .ToList();
    }
}
