# CV Extract — Design Document

**Resume Matching & Scoring** — a full-stack app that scores a CV against a target role.
A user picks a role, uploads a CV (PDF/DOCX), and the system extracts the CV text, compares
it against the role's job description, and returns a **match verdict**, a **match percentage**,
and the candidate's **top 10 skills** with confidence percentages plus a short rationale.

> All diagrams are written in [Mermaid](https://mermaid.js.org/). GitHub, VS Code (with the
> Markdown Preview Mermaid extension), and most Markdown viewers render them inline.

| Layer | Technology |
|-------|-----------|
| Frontend | React + Vite + TypeScript (SPA) |
| Backend | ASP.NET Core Web API (.NET 10, C#) |
| Database | Azure SQL Database via Entity Framework Core |
| CV extraction | Azure AI Document Intelligence (`prebuilt-read`) |
| Scoring & skills | Azure OpenAI (chat completions, JSON output) |
| IaC / CI-CD | Bicep + Azure DevOps pipelines |

A **mock mode** (`Features:UseMockServices = true`) plus an in-memory database lets the whole
flow run locally with zero Azure setup.

---

## Table of contents

1. [System context diagram (C4 L1)](#1-system-context-diagram-c4-l1)
2. [Container diagram (C4 L2)](#2-container-diagram-c4-l2)
3. [Component diagram (backend, C4 L3)](#3-component-diagram-backend-c4-l3)
4. [Class diagram](#4-class-diagram)
5. [Sequence diagram — Analyze a CV](#5-sequence-diagram--analyze-a-cv)
6. [Sequence diagram — Load roles & job description](#6-sequence-diagram--load-roles--job-description)
7. [Activity / flow diagram — Analyze pipeline](#7-activity--flow-diagram--analyze-pipeline)
8. [State diagram — Frontend UI state](#8-state-diagram--frontend-ui-state)
9. [Data model (ER diagram)](#9-data-model-er-diagram)
10. [Data flow diagram (DFD level 1)](#10-data-flow-diagram-dfd-level-1)
11. [Physical / deployment diagram](#11-physical--deployment-diagram)
12. [Error handling & HTTP status mapping](#12-error-handling--http-status-mapping)
13. [Configuration & feature toggles](#13-configuration--feature-toggles)
14. [CI/CD architecture (Azure DevOps)](#14-cicd-architecture-azure-devops)

---

## 1. System context diagram (C4 L1)

Who and what the system talks to.

```mermaid
flowchart TB
    user(["👤 Candidate / Recruiter"])

    subgraph system["CV Extract System"]
        app["Resume Matching &amp; Scoring<br/>(SPA + Web API)"]
    end

    di["Azure AI<br/>Document Intelligence<br/>(prebuilt-read)"]
    oai["Azure OpenAI<br/>(chat completions)"]
    sql["Azure SQL Database"]

    user -->|"Picks role, uploads CV,<br/>views result (HTTPS)"| app
    app -->|"Extract text from PDF/DOCX"| di
    app -->|"Score CV vs JD<br/>(JSON output)"| oai
    app -->|"Read job descriptions (TDS/1433)"| sql

    classDef ext fill:#e8f0fe,stroke:#4285f4,color:#000;
    classDef sys fill:#d6f5d6,stroke:#34a853,color:#000;
    class di,oai,sql ext;
    class app sys;
```

---

## 2. Container diagram (C4 L2)

The runtime pieces and how they communicate.

```mermaid
flowchart TB
    user(["👤 User (browser)"])

    subgraph spa["Frontend — React SPA (Static Web App)"]
        ui["App.tsx + components<br/>RoleSelector · FileUpload ·<br/>JobDescriptionPanel · ResultsCard"]
        apiclient["api.ts<br/>(fetch wrapper)"]
        clientval["fileValidation.ts<br/>(client-side checks)"]
    end

    subgraph api["Backend — ASP.NET Core Web API (App Service)"]
        ctrls["Controllers<br/>JobDescriptions · Resume"]
        svc["Service layer<br/>Extraction · Scoring"]
        repo["Repository<br/>JobDescriptionRepository"]
        ef["EF Core (AppDbContext)"]
    end

    sql[("Azure SQL Database<br/>JobDescriptions")]
    di["Azure AI Document Intelligence"]
    oai["Azure OpenAI"]

    user --> ui
    ui --> clientval
    ui --> apiclient
    apiclient -->|"REST / JSON + multipart<br/>(HTTPS, CORS)"| ctrls

    ctrls --> svc
    ctrls --> repo
    repo --> ef
    ef -->|"TDS 1433"| sql
    svc -->|"PDF/DOCX bytes"| di
    svc -->|"prompts → JSON"| oai

    classDef front fill:#fef7e0,stroke:#fbbc04,color:#000;
    classDef back fill:#d6f5d6,stroke:#34a853,color:#000;
    classDef data fill:#e8f0fe,stroke:#4285f4,color:#000;
    class ui,apiclient,clientval front;
    class ctrls,svc,repo,ef back;
    class sql,di,oai data;
```

---

## 3. Component diagram (backend, C4 L3)

Internal structure of the Web API. Interfaces are resolved by DI to **real Azure** clients or
**in-process mocks** depending on `Features:UseMockServices`.

```mermaid
flowchart TB
    subgraph web["Web layer"]
        rc["ResumeController<br/>POST /api/resume/analyze"]
        jc["JobDescriptionsController<br/>GET /api/job-descriptions[/{key}]"]
        cors["CORS policy 'frontend'"]
        form["FormOptions<br/>(multipart size limit)"]
    end

    subgraph val["Validation"]
        rfv["ResumeFileValidator<br/>(ext + MIME + size)"]
    end

    subgraph services["Service layer"]
        ides["IDocumentExtractionService"]
        diev["DocumentIntelligenceExtractionService"]
        mdes["MockDocumentExtractionService"]
        iss["IScoringService"]
        ss["ScoringService<br/>(prompt · parse · clamp · threshold)"]
        icg["IChatCompletionGateway"]
        aoai["AzureOpenAIChatGateway"]
        mcg["MockChatCompletionGateway"]
    end

    subgraph data["Data layer"]
        ijr["IJobDescriptionRepository"]
        jr["JobDescriptionRepository"]
        ctx["AppDbContext (EF Core)"]
        seed["SeedData (3 roles)"]
    end

    subgraph opts["Options (bound config)"]
        o["DatabaseOptions · AzureSqlOptions<br/>DocumentIntelligenceOptions · AzureOpenAIOptions<br/>ScoringOptions · FeatureOptions · CorsOptions"]
    end

    rc --> rfv
    rc --> ides
    rc --> iss
    rc --> ijr
    jc --> ijr

    ides -. "mock mode" .-> mdes
    ides -. "azure mode" .-> diev
    iss --> ss
    ss --> icg
    icg -. "mock mode" .-> mcg
    icg -. "azure mode" .-> aoai

    ijr --> jr --> ctx
    ctx --> seed

    diev --> EXTDI["Azure Document Intelligence"]:::ext
    aoai --> EXTOAI["Azure OpenAI"]:::ext
    ctx --> EXTSQL[("Azure SQL / InMemory")]:::ext

    o -.binds.-> services
    o -.binds.-> data
    o -.binds.-> web

    classDef ext fill:#e8f0fe,stroke:#4285f4,color:#000;
```

---

## 4. Class diagram

Key domain types, DTOs, services, and their relationships.

```mermaid
classDiagram
    direction LR

    class JobDescription {
        +int Id
        +string RoleKey
        +string RoleDisplayName
        +string Description
        +string RequiredSkills
        +DateTime CreatedAt
        +DateTime UpdatedAt
    }

    class IJobDescriptionRepository {
        <<interface>>
        +GetAllAsync(ct) IReadOnlyList~JobDescription~
        +GetByRoleKeyAsync(roleKey, ct) JobDescription?
    }
    class JobDescriptionRepository
    IJobDescriptionRepository <|.. JobDescriptionRepository
    JobDescriptionRepository --> AppDbContext

    class AppDbContext {
        +DbSet~JobDescription~ JobDescriptions
        +OnModelCreating(builder)
    }
    AppDbContext "1" o-- "many" JobDescription

    class IDocumentExtractionService {
        <<interface>>
        +ExtractTextAsync(stream, fileName, ct) string
    }
    class DocumentIntelligenceExtractionService
    class MockDocumentExtractionService
    IDocumentExtractionService <|.. DocumentIntelligenceExtractionService
    IDocumentExtractionService <|.. MockDocumentExtractionService

    class IScoringService {
        <<interface>>
        +ScoreAsync(cvText, jd, requiredSkills, ct) ScoringResult
    }
    class ScoringService
    IScoringService <|.. ScoringService

    class IChatCompletionGateway {
        <<interface>>
        +GetJsonCompletionAsync(systemPrompt, userPrompt, ct) string
    }
    class AzureOpenAIChatGateway
    class MockChatCompletionGateway
    IChatCompletionGateway <|.. AzureOpenAIChatGateway
    IChatCompletionGateway <|.. MockChatCompletionGateway
    ScoringService --> IChatCompletionGateway

    class ScoringResult {
        +int MatchPercentage
        +bool IsMatched
        +IReadOnlyList~SkillScore~ TopSkills
        +string Summary
    }
    class SkillScore {
        +string Skill
        +int Percentage
    }
    ScoringResult "1" o-- "1..10" SkillScore
    ScoringService ..> ScoringResult : returns

    class ResumeController {
        +Analyze(roleKey, file, ct) ActionResult
    }
    class JobDescriptionsController {
        +GetAll(ct)
        +GetByRoleKey(roleKey, ct)
    }
    ResumeController --> IJobDescriptionRepository
    ResumeController --> IDocumentExtractionService
    ResumeController --> IScoringService
    ResumeController ..> ResumeFileValidator
    JobDescriptionsController --> IJobDescriptionRepository

    class ResumeFileValidator {
        <<static>>
        +DefaultMaxBytes long
        +Validate(fileName, contentType, size) FileValidationResult
    }

    class AnalyzeResponseDto {
        +string RoleKey
        +bool IsMatched
        +int MatchPercentage
        +IReadOnlyList~SkillScoreDto~ TopSkills
        +string Summary
    }
    class SkillScoreDto {
        +string Skill
        +int Percentage
    }
    AnalyzeResponseDto "1" o-- "1..10" SkillScoreDto
    ResumeController ..> AnalyzeResponseDto : produces
```

---

## 5. Sequence diagram — Analyze a CV

The core happy path for `POST /api/resume/analyze`.

```mermaid
sequenceDiagram
    autonumber
    actor U as User (Browser)
    participant FE as React SPA
    participant RC as ResumeController
    participant V as ResumeFileValidator
    participant Repo as JobDescriptionRepository
    participant DB as Azure SQL
    participant EX as IDocumentExtractionService
    participant DI as Document Intelligence
    participant SS as ScoringService
    participant GW as IChatCompletionGateway
    participant AO as Azure OpenAI

    U->>FE: Select role + choose file, click "Analyze"
    FE->>FE: validateFile() (client-side ext/MIME/size)
    FE->>RC: POST /api/resume/analyze (multipart: roleKey, file)

    RC->>Repo: GetByRoleKeyAsync(roleKey)
    Repo->>DB: SELECT * FROM JobDescriptions WHERE RoleKey=@k
    DB-->>Repo: JobDescription | null
    Repo-->>RC: role
    alt role missing
        RC-->>FE: 400 Bad Request (unknown role)
    end

    RC->>V: Validate(fileName, contentType, length)
    alt invalid file
        RC-->>FE: 400 Bad Request (file error)
    end

    RC->>EX: ExtractTextAsync(stream, fileName)
    EX->>DI: AnalyzeDocument(prebuilt-read, bytes)
    DI-->>EX: extracted text
    alt extraction fails
        EX-->>RC: DocumentExtractionException
        RC-->>FE: 422 Unprocessable Entity
    end
    EX-->>RC: cvText

    RC->>SS: ScoreAsync(cvText, description, requiredSkills)
    SS->>SS: Build system + user prompt, truncate CV (24k chars)
    SS->>GW: GetJsonCompletionAsync(systemPrompt, userPrompt)
    GW->>AO: Chat completion (JSON output)
    AO-->>GW: raw JSON text
    GW-->>SS: raw
    SS->>SS: Extract JSON, parse, clamp 0-100,<br/>cap at 10 skills, apply threshold
    alt scoring/parse fails
        SS-->>RC: ScoringException
        RC-->>FE: 502 Bad Gateway
    end
    SS-->>RC: ScoringResult

    RC-->>FE: 200 OK (AnalyzeResponseDto)
    FE->>U: Render verdict, match bar, up to 10 skill bars, summary
```

---

## 6. Sequence diagram — Load roles & job description

Page load and role selection (`GET` endpoints).

```mermaid
sequenceDiagram
    autonumber
    actor U as User
    participant FE as React SPA
    participant JC as JobDescriptionsController
    participant Repo as JobDescriptionRepository
    participant DB as Azure SQL

    U->>FE: Open app
    FE->>JC: GET /api/job-descriptions
    JC->>Repo: GetAllAsync()
    Repo->>DB: SELECT RoleKey, RoleDisplayName ...
    DB-->>Repo: roles[]
    Repo-->>JC: roles[]
    JC-->>FE: 200 [{roleKey, roleDisplayName}]
    FE->>U: Render radio group

    U->>FE: Select a role
    FE->>JC: GET /api/job-descriptions/{roleKey}
    JC->>Repo: GetByRoleKeyAsync(roleKey)
    Repo->>DB: SELECT * WHERE RoleKey=@k
    DB-->>Repo: role | null
    alt found
        Repo-->>JC: role
        JC-->>FE: 200 {roleKey, name, description, requiredSkills[]}
        FE->>U: Show job description panel
    else not found
        JC-->>FE: 404 Not Found
    end
```

---

## 7. Activity / flow diagram — Analyze pipeline

Backend decision flow with the exact failure exits.

```mermaid
flowchart TD
    start([POST /api/resume/analyze]) --> roleEmpty{roleKey present?}
    roleEmpty -- no --> e400a[400: roleKey required]
    roleEmpty -- yes --> loadRole[Load role from DB]
    loadRole --> roleFound{role exists?}
    roleFound -- no --> e400b[400: unknown role]
    roleFound -- yes --> fileNull{file present?}
    fileNull -- no --> e400c[400: file required]
    fileNull -- yes --> validate[Validate ext + MIME + size]
    validate --> valid{valid?}
    valid -- no --> e400d[400: file error]
    valid -- yes --> extract[Extract text via Document Intelligence]
    extract --> exOk{extraction ok?}
    exOk -- no --> e422[422: extraction failed]
    exOk -- yes --> score[ScoringService.ScoreAsync]
    score --> prompt[Build prompts + truncate CV to 24k]
    prompt --> callgw[Call OpenAI gateway]
    callgw --> parse[Extract + parse JSON]
    parse --> parseOk{valid JSON?}
    parseOk -- no --> e502a[502: malformed/invalid]
    parseOk -- yes --> normalize[Clamp 0-100, cap at 10 skills,<br/>apply match threshold]
    normalize --> ok200[200: AnalyzeResponseDto]

    classDef err fill:#fdecea,stroke:#d93025,color:#000;
    classDef good fill:#e6f4ea,stroke:#188038,color:#000;
    class e400a,e400b,e400c,e400d,e422,e502a err;
    class ok200 good;
```

---

## 8. State diagram — Frontend UI state

How the SPA moves between states as the user interacts.

```mermaid
stateDiagram-v2
    [*] --> LoadingRoles
    LoadingRoles --> RolesError: fetch fails
    LoadingRoles --> Idle: roles loaded
    RolesError --> LoadingRoles: retry

    Idle --> RoleSelected: pick role
    RoleSelected --> RoleSelected: job description loaded
    RoleSelected --> FileChosen: valid file selected
    RoleSelected --> FileInvalid: invalid file
    FileInvalid --> FileChosen: valid file selected

    FileChosen --> Analyzing: click Analyze (role+file ready)
    Analyzing --> ResultShown: 200 OK
    Analyzing --> AnalyzeError: 4xx / 5xx / network

    ResultShown --> RoleSelected: change role
    ResultShown --> FileChosen: change file
    AnalyzeError --> FileChosen: retry / change file
```

---

## 9. Data model (ER diagram)

Persistence is a single table; the API derives `RequiredSkills[]` by splitting the stored string.

```mermaid
erDiagram
    JOB_DESCRIPTIONS {
        int Id PK "identity"
        nvarchar(50) RoleKey UK "unique, required"
        nvarchar(100) RoleDisplayName "required"
        nvarchar_max Description "required"
        nvarchar_max RequiredSkills "comma/JSON list, required"
        datetime2 CreatedAt
        datetime2 UpdatedAt
    }
```

**Notes**
- Table: `JobDescriptions`. PK `Id`; **unique index** on `RoleKey`.
- Seeded with **3 roles** via EF Core `HasData` (applied by the SQL migration, and by
  `EnsureCreated` in InMemory mode). An idempotent `backend/db/seed.sql` is also provided.
- `RequiredSkills` is stored as a single string and split into a list by
  `JobDescriptionsController.SplitSkills` (handles comma- or JSON-array-style content).
- **Uploaded CVs are not persisted** — they exist only in memory during request processing.

---

## 10. Data flow diagram (DFD level 1)

Movement of data through processes and stores (Gane–Sarson style).

```mermaid
flowchart LR
    user(["User"])

    subgraph processes
        p1["P1<br/>Validate file<br/>(client + server)"]
        p2["P2<br/>Extract CV text"]
        p3["P3<br/>Load job description"]
        p4["P4<br/>Score & normalize"]
    end

    ds1[("D1: JobDescriptions<br/>(Azure SQL)")]
    di["Document Intelligence"]
    oai["Azure OpenAI"]

    user -->|"roleKey + CV file"| p1
    p1 -->|"validated file stream"| p2
    p2 <-->|"bytes / extracted text"| di
    user -->|"roleKey"| p3
    p3 -->|"read role"| ds1
    ds1 -->|"description + required skills"| p4
    p2 -->|"cvText"| p4
    p4 <-->|"prompts / JSON result"| oai
    p4 -->|"AnalyzeResponseDto<br/>(verdict, %, top 10 skills, summary)"| user
```

---

## 11. Physical / deployment diagram

Provisioned by Bicep (`infra/bicep`) into a single resource group; CI/CD via Azure DevOps.

```mermaid
flowchart TB
    dev(["👤 User browser"])

    subgraph azure["Azure Subscription — Resource Group"]
        direction TB

        subgraph hosting["Hosting (West Central US)"]
            swa["Static Web App (Free)<br/>React SPA<br/>swa-cvextract-*"]
            plan["App Service Plan (Linux)"]
            app["App Service (app,linux)<br/>ASP.NET Core API<br/>app-cvextract-api-*<br/>HTTPS only · System-assigned MI"]
        end

        subgraph ai["AI services"]
            di["Document Intelligence (S0)<br/>kind=FormRecognizer<br/>di-cvextract-*"]
            oai["Azure OpenAI (S0)<br/>+ gpt deployment<br/>oai-cvextract-*"]
        end

        subgraph dbtier["Data"]
            sqlsrv["Azure SQL Server 12.0<br/>TLS 1.2 · firewall: AllowAllAzureIps"]
            sqldb[("Azure SQL DB (Basic, 2GB)<br/>JobDescriptions")]
        end
    end

    subgraph devops["Azure DevOps"]
        pinfra["azure-pipelines-infra.yml<br/>(what-if + deployment)"]
        papp["azure-pipelines-app.yml<br/>(build + deploy)"]
    end

    dev -->|HTTPS| swa
    dev -->|HTTPS / CORS| app
    app -->|"appsetting: keys + endpoints"| di
    app -->|"appsetting: keys + endpoints"| oai
    app -->|"TDS 1433 (encrypted)"| sqlsrv
    sqlsrv --- sqldb

    pinfra -.provisions.-> azure
    papp -.deploys API.-> app
    papp -.deploys SPA.-> swa

    classDef host fill:#fef7e0,stroke:#fbbc04,color:#000;
    classDef aisvc fill:#e8f0fe,stroke:#4285f4,color:#000;
    classDef data fill:#d6f5d6,stroke:#34a853,color:#000;
    class swa,plan,app host;
    class di,oai aisvc;
    class sqlsrv,sqldb data;
```

**Deployment notes**
- API runs as **App Service (Linux)**; its app settings are wired by Bicep to the SQL connection
  string and the AI endpoints/keys, with `Features__UseMockServices=false` in production.
- Frontend is an **Azure Static Web App (Free)**; the API's CORS `AllowedOrigins[0]` is set to the
  SWA hostname.
- API & SPA are hosted in a separate region (`hostingLocation`) from the AI/data resources.
- Production guidance: prefer **Managed Identity + Key Vault** over API keys (the service-client
  setup is isolated so swapping `ApiKeyCredential` → `DefaultAzureCredential` is contained).

---

## 12. Error handling & HTTP status mapping

| Condition | Where caught | HTTP status | Body |
|-----------|--------------|-------------|------|
| Missing/blank `roleKey` | `ResumeController` | `400` | `ApiError` |
| Unknown role | `ResumeController` (repo lookup) | `400` | `ApiError` |
| Missing file | `ResumeController` | `400` | `ApiError` |
| Bad extension / MIME / size / empty | `ResumeFileValidator` | `400` | `ApiError` |
| Text extraction failure | `DocumentExtractionException` | `422` | `ApiError` (+ detail) |
| Scoring / model / JSON-parse failure | `ScoringException` | `502` | `ApiError` (+ detail) |
| Role not found (GET by key) | `JobDescriptionsController` | `404` | `ApiError` |
| Success | `ResumeController` | `200` | `AnalyzeResponseDto` |

`ApiError` is `{ "message": string, "detail"?: string }`; the SPA surfaces `message` to the user.

**Defensive guarantees in `ScoringService`:**
- Tolerates prose/code-fence wrapping by extracting the outermost `{ ... }`.
- Clamps `matchPercentage` and each skill `percentage` to `0–100`.
- Returns **up to 10** skills (falls back to a single `N/A`/`0` entry if the model returns none).
- `isMatched = matchPercentage >= Scoring:MatchThreshold` (default 60).
- Truncates CV text to **24,000 chars** before prompting.

---

## 13. Configuration & feature toggles

```mermaid
flowchart LR
    cfg["Configuration<br/>(appsettings · env · user-secrets)"] --> dopt[DatabaseOptions]
    cfg --> sqlopt[AzureSqlOptions]
    cfg --> diopt[DocumentIntelligenceOptions]
    cfg --> oaiopt[AzureOpenAIOptions]
    cfg --> scopt[ScoringOptions]
    cfg --> fopt[FeatureOptions]
    cfg --> copt[CorsOptions]

    dopt -->|InMemory vs SqlServer| dbsel{DB provider}
    fopt -->|UseMockServices| svcsel{Service mode}

    dbsel -- InMemory --> mem["EnsureCreated + seed"]
    dbsel -- SqlServer --> mig["Migrate() on startup"]

    svcsel -- true --> mocks["MockDocumentExtractionService<br/>MockChatCompletionGateway"]
    svcsel -- false --> real["DocumentIntelligenceExtractionService<br/>AzureOpenAIChatGateway"]
```

| Setting | Purpose | Default |
|---------|---------|---------|
| `Database:Provider` | `InMemory` or `SqlServer` | `InMemory` |
| `AzureSql:ConnectionString` | SQL connection string | _(empty)_ |
| `DocumentIntelligence:Endpoint` / `:ApiKey` / `:ModelId` | DI config | _empty / empty /_ `prebuilt-read` |
| `AzureOpenAI:Endpoint` / `:ApiKey` / `:DeploymentName` | OpenAI config | _(empty)_ |
| `Scoring:MatchThreshold` | Min % for `isMatched` | `60` |
| `Features:UseMockServices` | Mocks vs real Azure | `true` |
| `Cors:AllowedOrigins` | Allowed frontend origins | `http://localhost:5173` |

---

## 14. CI/CD architecture (Azure DevOps)

End-to-end flow from a developer commit to running staging/production environments — modeled on
the Azure DevOps reference architecture and mapped to this repo's two pipelines
(`infra/pipelines/azure-pipelines-infra.yml` and `azure-pipelines-app.yml`).

> Rendered image: [`docs/diagrams/14-cicd-architecture.png`](docs/diagrams/14-cicd-architecture.png)

![CI/CD architecture](docs/diagrams/14-cicd-architecture.png)

```mermaid
flowchart LR
    dev["①&nbsp;Development machine<br/>VS Code / Visual Studio"]
    repos["②&nbsp;Azure Repos (Git)<br/>main branch"]
    proj["③&nbsp;Azure DevOps project<br/>cvextract"]

    dev -->|git push| repos --> proj

    subgraph triggers["④ CI triggers"]
        direction TB
        tApp["App pipeline<br/>trigger: main<br/>paths: backend/** · frontend/**"]
        tInfra["Infra pipeline<br/>trigger: manual / on-demand"]
    end
    proj --> triggers

    subgraph pipelines["⑤ Azure Pipelines (ubuntu-latest)"]
        direction TB
        infra["INFRA<br/>Validate (what-if) →<br/>Deploy: az deployment sub create<br/>(Bicep)"]
        appci["APP<br/>Discover (by tag) →<br/>Test (dotnet test) →<br/>Build/Publish API + npm build SPA"]
    end
    tInfra --> infra
    tApp --> appci

    arts["⑥&nbsp;Artifacts<br/>API publish output<br/>frontend/dist"]
    appci --> arts

    gate{"⑦&nbsp;Environment<br/>approval gate<br/>(prod sign-off)"}
    infra --> gate
    arts --> gate

    infra -->|provisions| staging
    infra -->|provisions| prod
    gate -->|deploy| staging
    gate -->|deploy| prod

    subgraph staging["⑧ STAGING (rg-cvextract-dev/test)"]
        direction TB
        sPlan["App Service plan (Linux)"]
        sApi["App Service — API"]
        sSwa["Static Web App — SPA"]
        sSql[("Azure SQL")]
        sAi["Doc Intelligence + OpenAI"]
    end

    subgraph prod["⑨ PRODUCTION (rg-cvextract-prod)"]
        direction TB
        pPlan["App Service plan (Linux)"]
        pApi["App Service — API"]
        pSwa["Static Web App — SPA"]
        pSql[("Azure SQL")]
        pAi["Doc Intelligence + OpenAI"]
    end

    users(["⑩ End users (HTTPS)"])
    sSwa -.-> users
    pSwa -.-> users

    classDef src fill:#ede7f6,stroke:#673ab7,color:#000;
    classDef pipe fill:#e3f2fd,stroke:#1565c0,color:#000;
    classDef env fill:#e8f5e9,stroke:#2e7d32,color:#000;
    class dev,repos,proj src;
    class infra,appci,arts pipe;
    class sPlan,sApi,sSwa,sSql,sAi,pPlan,pApi,pSwa,pSql,pAi env;
```

**Flow (numbered)**
1. Developer commits in **VS Code / Visual Studio** on the dev machine.
2. `git push` to **Azure Repos** (`main`).
3. Lands in the **Azure DevOps project** `cvextract`.
4. **CI triggers** — the *app* pipeline auto-runs on pushes to `main` touching `backend/**` or
   `frontend/**`; the *infra* pipeline is run manually/on-demand.
5. **Azure Pipelines** runs on `ubuntu-latest`: infra does **what-if → `az deployment sub create`**;
   app does **Discover (resolve names by tag) → `dotnet test` → publish API + `npm run build` SPA**.
6. Build outputs become **artifacts** (API publish folder + `frontend/dist`).
7. The **environment approval gate** (`cvextract-prod`) pauses prod deploys for sign-off;
   `dev`/`test` proceed without a gate.
8. **Staging** (`rg-cvextract-dev` / `-test`) receives the deploy: App Service (API) + Static Web App
   (SPA), backed by Azure SQL, Document Intelligence, and Azure OpenAI.
9. **Production** (`rg-cvextract-prod`) mirrors staging after approval.
10. **End users** reach the SPA over HTTPS, which calls the API (CORS-restricted to the SWA origin).

---

*Generated for the `cv-extract` repository. Diagrams reflect the source under `backend/`,
`frontend/`, and `infra/` as of this commit.*
