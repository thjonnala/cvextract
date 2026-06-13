using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace CvExtract.Api.Data;

/// <summary>
/// Used only by the EF Core tools (<c>dotnet ef migrations add</c> / <c>database update</c>).
/// Always targets PostgreSQL so generated migrations match the runtime provider. No live
/// database is required to scaffold a migration.
/// </summary>
public sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        // A real connection string is supplied at runtime; this placeholder only lets the
        // Npgsql provider build the model for migration scaffolding.
        var raw = Environment.GetEnvironmentVariable("Database__ConnectionString")
            ?? "Host=localhost;Port=5432;Database=cvextract;Username=postgres;Password=postgres";

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(NpgsqlConnectionString.Normalize(raw))
            .Options;

        return new AppDbContext(options);
    }
}
