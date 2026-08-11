# Resume Matching & Scoring

A full-stack app that scores a CV against a target role. Pick a role, upload a CV (PDF or DOCX),
and the system extracts the CV text, compares it against the role's job description, and returns a
**match verdict**, a **match percentage**, and the candidate's **top 10 skills** with confidence
percentages plus a short rationale.

A static **GitHub Pages** frontend calling the consolidated **thiru-apps-api** (Azure):

| Layer | Technology |
|-------|-----------|
| Frontend | React + Vite + TypeScript → **GitHub Pages** |
| Backend | ASP.NET Core Web API (.NET 10, C#) → **thiru-apps-api** (Azure App Service), under `/api/cv` |
| Database | **PostgreSQL** (local) / **Azure SQL** — shared `thiru-apps-db` (cloud) via Entity Framework Core |
| CV extraction | **PdfPig** (PDF) + **OpenXML SDK** (DOCX) — in-process, no service |
| Scoring & skills | **OpenAI-compatible LLM** — **Groq** (free, runs Llama); also works with Ollama/OpenRouter |

> **Runs locally with zero setup.** Defaults use an **in-memory** database and an in-process **mock**
> scorer, so the whole flow works without any database, API key, or external service. CV text
> extraction is always real (local libraries). Flip a few config values to use Postgres + a real LLM.

---

## Repository layout

```
cv-extract/
├── backend/
│   ├── Dockerfile                          # builds the API container
│   ├── CvExtract.slnx
│   ├── CvExtract.Api.http                  # REST Client / API examples
│   ├── src/CvExtract.Api/
│   │   ├── Controllers/                    # JobDescriptions + Resume endpoints
│   │   ├── Data/                           # DbContext, seed, Npgsql helpers, design-time factory
│   │   ├── Migrations/                     # EF Core PostgreSQL migration (incl. seed)
│   │   ├── Services/                       # LocalDocumentExtractionService, OpenAiCompatibleChatGateway, ScoringService
│   │   └── ...
│   └── tests/CvExtract.Api.Tests/          # xUnit tests
├── frontend/                               # React + Vite + TypeScript SPA
└── .github/workflows/                      # deploy-frontend (Pages) + backend-ci
```

---

## Run locally

**Backend** (in-memory DB + mock scorer — no setup):
```bash
cd backend/src/CvExtract.Api
dotnet run        # http://localhost:5218
```

**Frontend:**
```bash
cd frontend
cp .env.example .env      # VITE_API_BASE_URL defaults to http://localhost:5218
npm install
npm run dev               # http://localhost:5173
```

Select a role, upload any `.pdf`/`.docx`, and Analyze. Text extraction is real; scoring is the mock
(deterministic keyword overlap) unless you configure a real LLM below.

### Use a real LLM + PostgreSQL locally
Set these (via `appsettings.Development.json`, env vars, or user-secrets) and turn mocks off:
```jsonc
"Features": { "UseMockServices": false },
"Database": { "Provider": "Postgres", "ConnectionString": "Host=localhost;Database=cvextract;Username=postgres;Password=postgres" },
"Llm": { "Endpoint": "https://api.groq.com/openai/v1", "ApiKey": "<groq-key>", "Model": "llama-3.3-70b-versatile" }
```

---

## Configuration

| Setting | Purpose | Default |
|---------|---------|---------|
| `Database:Provider` | `Postgres` or `InMemory` | `InMemory` |
| `Database:ConnectionString` | Postgres conn string (Npgsql `key=value` **or** a `postgres://` URL) | _(empty)_ |
| `Llm:Endpoint` | OpenAI-compatible base URL | `https://api.groq.com/openai/v1` |
| `Llm:ApiKey` | LLM provider key (e.g. Groq) | _(empty)_ |
| `Llm:Model` | Model id | `llama-3.3-70b-versatile` |
| `Scoring:MatchThreshold` | Min % for `isMatched` | `60` |
| `Features:UseMockServices` | Use the mock scorer instead of the LLM | `true` |
| `Cors:AllowedOrigins` | Allowed frontend origins | `http://localhost:5173` |

Config keys map to env vars with `__` (e.g. `Database__ConnectionString`, `Llm__ApiKey`).

---

## Deployment

### 1. Push to GitHub
Create a GitHub repo and push this code to `main`.

### 2. Backend + database → thiru-apps-api (Azure)
The backend is **consolidated into the shared `thiru-apps-api` Azure App Service**, served under
**`/api/cv`**, with its data in the **`cv_`**-prefixed tables of the shared **Azure SQL** database
(`thiru-apps-db`). **Render is no longer used** (the old `render.yaml` has been removed).

- **Infrastructure** (App Service + Azure SQL + Key Vault) — the
  [`thiru-apps-infra`](https://dev.azure.com/thjonnala/thiru-apps-infra) repo (Bicep + pipelines).
- **Schema + seed** — owned by the `thiru-apps-db` database project (deployed as a DACPAC); the
  API does not migrate in production.
- The Groq LLM key (`Llm__ApiKey`) and allowed CORS origins are configured on the consolidated API.

### 3. Frontend → GitHub Pages
1. Repo **Settings → Pages → Build and deployment → Source: GitHub Actions**.
2. The API base URL is set in [`frontend/.env.production`](frontend/.env.production)
   (`https://thiru-apps-api.azurewebsites.net/api/cv`) — no Actions variable needed.
3. Push (or run the **Deploy frontend to GitHub Pages** workflow); it publishes `frontend/dist` to Pages.

The GitHub Actions workflows auto-run on push: `deploy-frontend.yml` (Pages) and
`backend-ci.yml` (build + test).

---

## API

| Method | Route | Description |
|--------|-------|-------------|
| `GET` | `/api/cv/job-descriptions` | All roles (key + display name) |
| `GET` | `/api/cv/job-descriptions/{roleKey}` | Full job description for one role |
| `POST` | `/api/cv/resume/analyze` | `multipart/form-data` (`roleKey` + `file`) → scored result |

**Status codes:** `400` bad role/file, `422` extraction failure, `502` LLM failure.

## Tests
```bash
cd backend && dotnet test
```
Covers `ScoringService` (parsing, clamping, threshold, malformed/upstream handling — the LLM call is
mocked via `IChatCompletionGateway`) and `ResumeFileValidator` (type/size validation).

## Notes
- No secrets in source. Provide them via the consolidated API's app settings / Key Vault / user-secrets.
- The frontend retries on load to ride out a cold start (the consolidated API runs Always On).
- Document extraction needs no key or network — it runs in-process.
