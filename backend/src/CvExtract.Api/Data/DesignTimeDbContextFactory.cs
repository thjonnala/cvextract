using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace CvExtract.Api.Data;

/// <summary>
/// Used only by the EF Core tools (<c>dotnet ef migrations add</c> / <c>database update</c>).
/// Always targets SQL Server so the generated migration is an Azure SQL migration, regardless of
/// the provider selected at runtime. No live database is required to scaffold a migration.
/// </summary>
public sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        // A real connection string is supplied at runtime via configuration; this placeholder is
        // only needed so the SqlServer provider can build the model for migration scaffolding.
        var connectionString = Environment.GetEnvironmentVariable("AzureSql__ConnectionString")
            ?? "Server=(localdb)\\mssqllocaldb;Database=CvExtract;Trusted_Connection=True;";

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer(connectionString)
            .Options;

        return new AppDbContext(options);
    }
}
