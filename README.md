# Resume Matching & Scoring

A full-stack app that scores a CV against a target role. Pick a role, upload a CV (PDF or DOCX),
and the system extracts the CV text, compares it against the role's job description, and returns a
**match verdict**, a **match percentage**, and the candidate's **top 3 skills** with confidence
percentages plus a short rationale.

| Layer | Technology |
|-------|-----------|
| Frontend | React + Vite + TypeScript |
| Backend | ASP.NET Core Web API (.NET 10, C#) |
| Database | Azure SQL Database via Entity Framework Core |
| CV extraction | Azure AI Document Intelligence (prebuilt-read) |
| Scoring & skills | Azure OpenAI (chat completions, JSON output) |

> **Runs locally with zero Azure setup.** The backend ships with in-process **mock** implementations
> of Document Intelligence and Azure OpenAI and an **in-memory** database, so you can run the whole
> flow end to end before provisioning anything. Flip a few config values to use the real services.

---

## Repository layout

```
cv-extract/
├── backend/
│   ├── CvExtract.slnx
│   ├── CvExtract.Api.http                 # REST Client / API examples
│   ├── db/seed.sql                        # Idempotent SQL seed (alternative to the migration seed)
│   ├── src/CvExtract.Api/
│   │   ├── Controllers/                   # JobDescriptions + Resume endpoints
│   │   ├── Data/                          # DbContext, seed data, design-time factory
│   │   ├── Entities/                      # JobDescription entity
│   │   ├── Migrations/                    # EF Core migration (incl. seed)
│   │   ├── Models/                        # API DTOs
│   │   ├── Options/                       # Strongly-typed config
│   │   ├── Repositories/                  # IJobDescriptionRepository
│   │   ├── Services/                      # Extraction + scoring services (+ Mocks/)
│   │   └── Validation/                    # ResumeFileValidator
│   └── tests/CvExtract.Api.Tests/         # xUnit tests (scoring + file validation)
└── frontend/                             # React + Vite + TypeScript SPA
```

---

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- [Node.js 20+](https://nodejs.org/) and npm
- (Optional, for real Azure) An Azure subscription
- (Optional) `dotnet-ef` CLI for migrations: `dotnet tool install --global dotnet-ef`

---

## Quick start (local, mock mode — no Azure needed)

**1. Backend**

```bash
cd backend/src/CvExtract.Api
dotnet run
```

The API starts on `http://localhost:5218`. On startup it creates the in-memory database and seeds
the three roles. `Features:UseMockServices` is `true` by default, so uploads are scored by the
in-process mock (which does a real keyword overlap so results vary with the CV).

**2. Frontend**

```bash
cd frontend
cp .env.example .env      # VITE_API_BASE_URL defaults to http://localhost:5218
npm install
npm run dev
```

Open the printed URL (default `http://localhost:5173`). Select a role, upload any `.pdf`/`.docx`,
and click **Analyze**.

---

## Configuration

All settings are read from configuration (`appsettings.json`, `appsettings.Development.json`,
environment variables, or [user-secrets](https://learn.microsoft.com/aspnet/core/security/app-secrets)).
**No secrets are hardcoded, and none should be committed.**

| Setting | Purpose | Default |
|---------|---------|---------|
| `Database:Provider` | `InMemory` or `SqlServer` | `InMemory` |
| `AzureSql:ConnectionString` | Azure SQL connection string | _(empty)_ |
| `DocumentIntelligence:Endpoint` | Document Intelligence endpoint | _(empty)_ |
| `DocumentIntelligence:ApiKey` | Document Intelligence key | _(empty)_ |
| `DocumentIntelligence:ModelId` | Prebuilt model id | `prebuilt-read` |
| `AzureOpenAI:Endpoint` | Azure OpenAI endpoint | _(empty)_ |
| `AzureOpenAI:ApiKey` | Azure OpenAI key | _(empty)_ |
| `AzureOpenAI:DeploymentName` | Chat deployment name | _(empty)_ |
| `Scoring:MatchThreshold` | Min % for `isMatched` to be true | `60` |
| `Features:UseMockServices` | Use in-process mocks instead of Azure | `true` |
| `Cors:AllowedOrigins` | Allowed frontend origins | `http://localhost:5173` |

### Storing secrets locally (recommended)

Use user-secrets instead of editing `appsettings.Development.json`:

```bash
cd backend/src/CvExtract.Api
dotnet user-secrets init
dotnet user-secrets set "AzureOpenAI:ApiKey" "<key>"
dotnet user-secrets set "DocumentIntelligence:ApiKey" "<key>"
dotnet user-secrets set "AzureSql:ConnectionString" "<connection-string>"
```

> **Production:** prefer **Managed Identity** + **Azure Key Vault** over keys. The client setup in
> `Services/` is isolated so swapping `ApiKeyCredential` for `DefaultAzureCredential` is a small,
> contained change.

---

## Switching to real Azure resources

### 1. Provision

- **Azure SQL Database** — create a server + database; copy the ADO.NET connection string.
- **Azure AI Document Intelligence** (a.k.a. Form Recognizer) — create the resource; copy the
  endpoint and a key.
- **Azure OpenAI** — create the resource, deploy a chat model (e.g. a GPT-5.4-mini deployment), and
  copy the endpoint, a key, and the **deployment name**.

### 2. Configure

Set the values above (via user-secrets or environment variables) and turn off mocks:

```jsonc
// appsettings.Development.json (or user-secrets / env)
"Database":  { "Provider": "SqlServer" },
"Features":  { "UseMockServices": false }
```

### 3. Create the schema + seed (SQL Server)

The app auto-applies migrations on startup when `Database:Provider = SqlServer`. To do it manually:

```bash
cd backend/src/CvExtract.Api
# Point the tools at your DB (or rely on the migration auto-apply at startup):
export AzureSql__ConnectionString="<your-connection-string>"
dotnet ef database update
```

The migration creates the `JobDescriptions` table **and seeds the three roles**. A standalone,
idempotent SQL seed is also provided at `backend/db/seed.sql` if you prefer to seed by hand:

```bash
sqlcmd -S <server>.database.windows.net -d <db> -U <user> -P <password> -i backend/db/seed.sql
```

---

## Provisioning Azure (IaC + Azure DevOps pipelines)

Infrastructure-as-Code (Bicep) and Azure DevOps pipelines live in [`infra/`](infra/README.md). They
provision the resource group, Azure SQL, Document Intelligence, Azure OpenAI (+ a `gpt-5.4-mini`
deployment), an App Service for the API, and a Static Web App for the frontend — wiring the API's
app settings to the provisioned resources automatically.

- `infra/pipelines/azure-pipelines-infra.yml` — provisioning (what-if preview + `az deployment sub create`)
- `infra/pipelines/azure-pipelines-app.yml` — optional build & deploy of the API + frontend
- `infra/load-testing/pipelines/azure-pipelines-loadtest.yml` — Azure App Testing (Azure Load
  Testing): provisions the load-testing resource and runs a JMeter load test against the deployed
  API (see [`infra/load-testing/README.md`](infra/load-testing/README.md))

See [`infra/README.md`](infra/README.md) for the one-time Azure DevOps setup (service connection,
`cvextract-infra` variable group) and how to run it. You can also deploy the same Bicep locally with
`az deployment sub create`.

---

## API

Base URL: `http://localhost:5218`

| Method | Route | Description |
|--------|-------|-------------|
| `GET` | `/api/job-descriptions` | All roles (key + display name) for the radio buttons |
| `GET` | `/api/job-descriptions/{roleKey}` | Full job description for one role |
| `POST` | `/api/resume/analyze` | `multipart/form-data` with `roleKey` + `file`; returns the scored result |

**`POST /api/resume/analyze` response:**

```json
{
  "roleKey": "full_stack_developer",
  "isMatched": true,
  "matchPercentage": 78,
  "topSkills": [
    { "skill": "React", "percentage": 92 },
    { "skill": "C#/.NET", "percentage": 85 },
    { "skill": "Azure SQL", "percentage": 80 }
  ],
  "summary": "Strong full-stack alignment; gaps in container orchestration."
}
```

**Status codes:** `400` bad role/file, `422` extraction failure, `502` upstream Azure failure.

Try it with `backend/CvExtract.Api.http` (VS Code REST Client) — point the `analyze` request at a
real `.pdf`/`.docx` on disk.

---

## Tests

```bash
cd backend
dotnet test
```

Covers:
- **`ScoringService`** — JSON parsing, value clamping, exactly-3-skills guarantee, threshold logic,
  prose/code-fence tolerance, and malformed/upstream-failure handling (the OpenAI call is mocked via
  `IChatCompletionGateway`).
- **`ResumeFileValidator`** — accepts `.pdf`/`.docx`, rejects other extensions, MIME mismatches,
  empty files, and oversized files.

---

## How it works

1. The frontend loads roles (`GET /api/job-descriptions`) and renders a radio group.
2. Selecting a role fetches and displays its job description.
3. The file input accepts only `.pdf`/`.docx`; the file is validated **client-side** for type/size.
4. **Analyze** posts the role + file. The backend:
   - re-validates the file by extension, MIME, and size **before** any Azure call;
   - extracts text via Document Intelligence (or the mock);
   - loads the job description from the database;
   - calls Azure OpenAI (or the mock) with a strict JSON-output prompt;
   - parses defensively, clamps values, applies the match threshold, and returns the result.
5. The frontend renders the verdict badge, a match-percentage bar, three skill bars, and the summary.

CV contents and secrets are never logged, and uploaded files are not persisted beyond processing.
