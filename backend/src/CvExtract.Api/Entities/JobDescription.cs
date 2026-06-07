namespace CvExtract.Api.Entities;

/// <summary>
/// A target role and its job description, used to score uploaded CVs.
/// Maps to the <c>JobDescriptions</c> table in Azure SQL.
/// </summary>
public class JobDescription
{
    public int Id { get; set; }

    /// <summary>Stable machine key, e.g. <c>full_stack_developer</c>. Unique.</summary>
    public string RoleKey { get; set; } = string.Empty;

    /// <summary>Human-friendly name, e.g. "Full Stack Developer".</summary>
    public string RoleDisplayName { get; set; } = string.Empty;

    /// <summary>Full job description text.</summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>Comma-separated (or JSON) list of key skills for the role.</summary>
    public string RequiredSkills { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }
}
