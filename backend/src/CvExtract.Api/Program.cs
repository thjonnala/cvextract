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
builder.Services.Configure<LlmOptions>(builder.Configuration.GetSection(LlmOptions.SectionName));
builder.Services.Configure<ScoringOptions>(builder.Configuration.GetSection(ScoringOptions.SectionName));
builder.Services.Configure<FeatureOptions>(builder.Configuration.GetSection(FeatureOptions.SectionName));
builder.Services.Configure<CorsOptions>(builder.Configuration.GetSection(CorsOptions.SectionName));

var databaseOptions = builder.Configuration.GetSection(DatabaseOptions.SectionName).Get<DatabaseOptions>() ?? new();
var featureOptions = builder.Configuration.GetSection(FeatureOptions.SectionName).Get<FeatureOptions>() ?? new();
var corsOptions = builder.Configuration.GetSection(CorsOptions.SectionName).Get<CorsOptions>() ?? new();

var usePostgres = string.Equals(databaseOptions.Provider, "Postgres", StringComparison.OrdinalIgnoreCase);

// ---------------------------------------------------------------------------
// Database: PostgreSQL (migrations) or InMemory (zero-setup local run).
// ---------------------------------------------------------------------------
builder.Services.AddDbContext<AppDbContext>(opts =>
{
    if (usePostgres)
    {
        var raw = databaseOptions.ConnectionString;
        if (string.IsNullOrWhiteSpace(raw))
        {
            throw new InvalidOperationException(
                "Database:Provider is 'Postgres' but Database:ConnectionString is not configured.");
        }

        opts.UseNpgsql(NpgsqlConnectionString.Normalize(raw));
    }
    else
    {
        opts.UseInMemoryDatabase("CvExtract");
    }
});

builder.Services.AddScoped<IJobDescriptionRepository, JobDescriptionRepository>();

// ---------------------------------------------------------------------------
// Service layer. Document extraction is always local (open-source libs, no key).
// Scoring uses an OpenAI-compatible LLM (Groq) or an in-process mock.
// ---------------------------------------------------------------------------
builder.Services.AddScoped<IDocumentExtractionService, LocalDocumentExtractionService>();
builder.Services.AddScoped<IScoringService, ScoringService>();

if (featureOptions.UseMockServices)
{
    builder.Services.AddScoped<IChatCompletionGateway, MockChatCompletionGateway>();
}
else
{
    builder.Services.AddHttpClient<IChatCompletionGateway, OpenAiCompatibleChatGateway>(client =>
    {
        client.Timeout = TimeSpan.FromSeconds(100);
    });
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
    if (usePostgres)
    {
        db.Database.Migrate(); // applies migrations incl. the seed (HasData)
    }
    else
    {
        db.Database.EnsureCreated(); // InMemory: applies the HasData seed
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
