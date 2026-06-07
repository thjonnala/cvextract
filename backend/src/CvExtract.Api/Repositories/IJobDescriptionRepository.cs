using CvExtract.Api.Entities;

namespace CvExtract.Api.Repositories;

/// <summary>EF Core data access for <see cref="JobDescription"/>.</summary>
public interface IJobDescriptionRepository
{
    Task<IReadOnlyList<JobDescription>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<JobDescription?> GetByRoleKeyAsync(string roleKey, CancellationToken cancellationToken = default);
}
