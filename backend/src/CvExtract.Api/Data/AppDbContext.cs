using CvExtract.Api.Entities;
using Microsoft.EntityFrameworkCore;

namespace CvExtract.Api.Data;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<JobDescription> JobDescriptions => Set<JobDescription>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<JobDescription>();

        entity.HasKey(j => j.Id);
        entity.Property(j => j.RoleKey).HasMaxLength(50).IsRequired();
        entity.HasIndex(j => j.RoleKey).IsUnique();
        entity.Property(j => j.RoleDisplayName).HasMaxLength(100).IsRequired();
        entity.Property(j => j.Description).IsRequired();          // NVARCHAR(MAX)
        entity.Property(j => j.RequiredSkills).IsRequired();       // NVARCHAR(MAX)
        entity.Property(j => j.CreatedAt);
        entity.Property(j => j.UpdatedAt);

        // Seed the three roles. Applied by the SQL migration and by InMemory EnsureCreated.
        entity.HasData(SeedData.JobDescriptions);
    }
}
