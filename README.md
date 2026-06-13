# Resume Matching & Scoring

A full-stack app that scores a CV against a target role. Pick a role, upload a CV (PDF or DOCX),
and the system extracts the CV text, compares it against the role's job description, and returns a
**match verdict**, a **match percentage**, and the candidate's **top 3 skills** with confidence
percentages plus a short rationale.

Fully **open-source stack**, deployable on free tiers (GitHub Pages + Render):

| Layer | Technology |
|-------|-----------|
| Frontend | React + Vite + TypeScript → **GitHub Pages** |
| Backend | ASP.NET Core Web API (.NET 10, C#) → **Render** (Docker) |
| Database | **PostgreSQL** via Entity Framework Core (Npgsql) |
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
│   ├── Dockerfile                          # builds the API for Render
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
├── .github/workflows/                      # deploy-frontend (Pages) + backend-ci
└── render.yaml                             # Render Blueprint (Postgres + API)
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

### 2. Backend + database → Render
1. Get a free **Groq API key** at <https://console.groq.com> (Keys).
2. In Render: **New → Blueprint**, connect the repo. `render.yaml` creates a free **PostgreSQL** db
   and the **Dockerized API** (connection string is wired automatically).
3. Set the env vars Render prompts for / flagged `sync: false`:
   - `Llm__ApiKey` = your Groq key
   - `Cors__AllowedOrigins__0` = your GitHub Pages origin, e.g. `https://<username>.github.io`
4. Deploy. EF Core migrations run on startup and seed the three roles. The API URL is
   `https://cvextract-api.onrender.com` (or similar).

### 3. Frontend → GitHub Pages
1. Repo **Settings → Pages → Build and deployment → Source: GitHub Actions**.
2. Repo **Settings → Secrets and variables → Actions → Variables**: add
   `VITE_API_BASE_URL` = your Render API URL.
3. Push (or run the **Deploy frontend to GitHub Pages** workflow). It builds with the correct base
   path (`/<repo>/`) and publishes to Pages.

The two GitHub Actions workflows auto-run on push: `deploy-frontend.yml` (Pages) and
`backend-ci.yml` (build + test). Render auto-deploys the backend on push when connected.

---

## API

| Method | Route | Description |
|--------|-------|-------------|
| `GET` | `/api/job-descriptions` | All roles (key + display name) |
| `GET` | `/api/job-descriptions/{roleKey}` | Full job description for one role |
| `POST` | `/api/resume/analyze` | `multipart/form-data` (`roleKey` + `file`) → scored result |

**Status codes:** `400` bad role/file, `422` extraction failure, `502` LLM failure.

## Tests
```bash
cd backend && dotnet test
```
Covers `ScoringService` (parsing, clamping, threshold, malformed/upstream handling — the LLM call is
mocked via `IChatCompletionGateway`) and `ResumeFileValidator` (type/size validation).

## Notes
- No secrets in source. Provide them via Render env vars / GitHub Actions variables / user-secrets.
- Render's free tier sleeps when idle; the frontend retries on load to ride out the cold start.
- Document extraction needs no key or network — it runs in-process.
