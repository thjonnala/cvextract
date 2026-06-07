using CvExtract.Api.Data;
using CvExtract.Api.Options;
using CvExtract.Api.Repositories;
using CvExtract.Api.Services;
using CvExtract.Api.Services.Mocks;
using CvExtract.Api.Validation;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// ---------------------------------------------------------------------------
// Configuration (bound from appsettings / environment / user-secrets).
// ---------------------------------------------------------------------------
builder.Services.Configure<DatabaseOptions>(builder.Configuration.GetSection(DatabaseOptions.SectionName));
builder.Services.Configure<AzureSqlOptions>(builder.Configuration.GetSection(AzureSqlOptions.SectionName));
builder.Services.Configure<DocumentIntelligenceOptions>(builder.Configuration.GetSection(DocumentIntelligenceOptions.SectionName));
builder.Services.Configure<AzureOpenAIOptions>(builder.Configuration.GetSection(AzureOpenAIOptions.SectionName));
builder.Services.Configure<ScoringOptions>(builder.Configuration.GetSection(ScoringOptions.SectionName));
builder.Services.Configure<FeatureOptions>(builder.Configuration.GetSection(FeatureOptions.SectionName));
builder.Services.Configure<CorsOptions>(builder.Configuration.GetSection(CorsOptions.SectionName));

var databaseOptions = builder.Configuration.GetSection(DatabaseOptions.SectionName).Get<DatabaseOptions>() ?? new();
var featureOptions = builder.Configuration.GetSection(FeatureOptions.SectionName).Get<FeatureOptions>() ?? new();
var corsOptions = builder.Configuration.GetSection(CorsOptions.SectionName).Get<CorsOptions>() ?? new();

// ---------------------------------------------------------------------------
// Database: Azure SQL (migrations) or InMemory (zero-setup local run).
// ---------------------------------------------------------------------------
builder.Services.AddDbContext<AppDbContext>(opts =>
{
    if (string.Equals(databaseOptions.Provider, "SqlServer", StringComparison.OrdinalIgnoreCase))
    {
        var connectionString = builder.Configuration["AzureSql:ConnectionString"];
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "Database:Provider is 'SqlServer' but AzureSql:ConnectionString is not configured.");
        }

        opts.UseSqlServer(connectionString);
    }
    else
    {
        opts.UseInMemoryDatabase("CvExtract");
    }
});

builder.Services.AddScoped<IJobDescriptionRepository, JobDescriptionRepository>();

// ---------------------------------------------------------------------------
// Service layer: real Azure clients, or in-process mocks for local runs.
// ---------------------------------------------------------------------------
builder.Services.AddScoped<IScoringService, ScoringService>();

if (featureOptions.UseMockServices)
{
    builder.Services.AddScoped<IDocumentExtractionService, MockDocumentExtractionService>();
    builder.Services.AddScoped<IChatCompletionGateway, MockChatCompletionGateway>();
}
else
{
    builder.Services.AddScoped<IDocumentExtractionService, DocumentIntelligenceExtractionService>();
    builder.Services.AddScoped<IChatCompletionGateway, AzureOpenAIChatGateway>();
}

// ---------------------------------------------------------------------------
// Web: controllers, CORS, multipart size limit, OpenAPI.
// ---------------------------------------------------------------------------
const string CorsPolicy = "frontend";
builder.Services.AddCors(options =>
{
    options.AddPolicy(CorsPolicy, policy =>
    {
        var origins = corsOptions.AllowedOrigins.Length > 0
            ? corsOptions.AllowedOrigins
            : ["http://localhost:5173"];
        policy.WithOrigins(origins).AllowAnyHeader().AllowAnyMethod();
    });
});

builder.Services.Configure<FormOptions>(opts =>
{
    opts.MultipartBodyLengthLimit = ResumeFileValidator.DefaultMaxBytes + 1024;
});

builder.Services.AddControllers();
builder.Services.AddOpenApi();

var app = builder.Build();

// ---------------------------------------------------------------------------
// Database initialization / seeding.
// ---------------------------------------------------------------------------
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    if (string.Equals(databaseOptions.Provider, "SqlServer", StringComparison.OrdinalIgnoreCase))
    {
        // Apply migrations (which include the seed via HasData).
        db.Database.Migrate();
    }
    else
    {
        // InMemory: EnsureCreated applies the HasData seed.
        db.Database.EnsureCreated();
    }
}

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseCors(CorsPolicy);
app.MapControllers();

app.Run();

// Exposed so the integration/unit test host can reference the entry point if needed.
public partial class Program;
