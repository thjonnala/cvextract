using CvExtract.Api.Data;
using CvExtract.Api.Entities;
using Microsoft.EntityFrameworkCore;

namespace CvExtract.Api.Repositories;

public sealed class JobDescriptionRepository(AppDbContext db) : IJobDescriptionRepository
{
    public async Task<IReadOnlyList<JobDescription>> GetAllAsync(CancellationToken cancellationToken = default) =>
        await db.JobDescriptions
            .AsNoTracking()
            .OrderBy(j => j.Id)
            .ToListAsync(cancellationToken);

    public async Task<JobDescription?> GetByRoleKeyAsync(
        string roleKey,
        CancellationToken cancellationToken = default) =>
        await db.JobDescriptions
            .AsNoTracking()
            .FirstOrDefaultAsync(j => j.RoleKey == roleKey, cancellationToken);
}
