# CvExtract — Azure App Testing (Azure Load Testing)

Provisions an [Azure App Testing / Azure Load Testing](https://learn.microsoft.com/azure/load-testing/)
resource and runs a JMeter load test against the deployed CvExtract API from an Azure DevOps
pipeline. (Azure App Testing is the umbrella service that now hosts Azure Load Testing and
Playwright Workspaces; the load-testing resource type is `Microsoft.LoadTestService/loadtests`.)

| Resource | Bicep type | Notes |
|----------|-----------|-------|
| Resource group | `Microsoft.Resources/resourceGroups` | `rg-cvextract-loadtest` (shared by all envs) |
| Load testing resource | `Microsoft.LoadTestService/loadtests` | `lt-cvextract`; billed per virtual-user-hour, no idle cost |

```
infra/load-testing/
├── bicep/
│   ├── main.bicep                       # subscription scope: RG + load test resource
│   └── loadtest.bicep                   # the resource (+ optional data-plane role grant)
├── tests/
│   ├── cvextract-api.jmx                # JMeter plan: GET list + GET role detail (random role)
│   └── loadtest-config.yaml             # engines, env defaults, auto-stop, failure criteria
├── pipelines/
│   └── azure-pipelines-loadtest.yml     # provision + run, publishes results artifact
└── README.md
```

- **Target ADO**: https://dev.azure.com/thjonnala/cvextract
- **Target subscription**: `31a21eaa-42db-48df-a536-821e6d0cf991`

---

## What the test does

Each virtual user loops for the configured duration with 100–500 ms think time:

1. `GET /api/job-descriptions` — list all roles
2. `GET /api/job-descriptions/{roleKey}` — detail for a random role
   (`full_stack_developer` / `architect` / `engineering_manager`)

Both assert HTTP 200. The load shape is driven by environment variables the pipeline passes to
the JMeter engines (`apiHost`, `protocol`, `threads`, `rampUpSeconds`, `durationSeconds`), so the
same JMX runs locally and in Azure.

**The run fails** (and fails the pipeline) if any criterion in
[`tests/loadtest-config.yaml`](tests/loadtest-config.yaml) trips:

| Criterion | Threshold |
|-----------|-----------|
| `avg(response_time_ms)` | > 3000 ms |
| `p95(response_time_ms)` | > 5000 ms |
| `percentage(error)` | > 10 % |

An auto-stop rule cancels the run if the error rate exceeds 90 % over 60 s.

---

## One-time setup in Azure DevOps

The pipeline reuses the infra setup from [`infra/README.md`](../README.md): the ARM service
connection and the **`cvextract-infra`** variable group (`azureServiceConnection` is the only
variable this pipeline needs). The `cvextract-<env>` environments are reused too, so the prod
approval gate also protects prod load tests.

The only extra requirement is the **data-plane role**: creating/running tests needs
**Load Test Contributor** on the load-testing resource — ARM Contributor is *not* enough. The
Provision stage tries to grant it to the pipeline principal automatically; if the principal can't
create role assignments, run this once as a subscription owner:

```bash
az role assignment create \
  --assignee <service-connection-client-id> \
  --role "Load Test Contributor" \
  --scope $(az group show -n rg-cvextract-loadtest --query id -o tsv)
```

Then create the pipeline: **Pipelines → New pipeline → Azure Repos Git → cvextract →
Existing Azure Pipelines YAML file** → `/infra/load-testing/pipelines/azure-pipelines-loadtest.yml`.

---

## Run it

Run the pipeline and pick the parameters (all optional):

| Parameter | Default | Meaning |
|-----------|---------|---------|
| `environmentName` | `dev` | Which env's App Service to discover (`rg-cvextract-<env>`, tag `application=cvextract`) |
| `targetUrl` | `auto` | Explicit URL to test instead of auto-discovery |
| `provisionInfra` | `true` | Run the Bicep stage first (idempotent; safe to leave on) |
| `engineInstances` | `1` | Parallel load engines — total users = engines × virtualUsers |
| `virtualUsers` | `20` | JMeter threads per engine |
| `rampUpSeconds` / `durationSeconds` | `30` / `120` | Load shape |

The pipeline prints the run statistics and the Azure portal link, and publishes the
`loadtest-results` artifact (CSV results + HTML dashboard report).

> The `dev` App Service runs on the **F1 (Free)** plan with `Features:UseMockServices=true` —
> expect modest throughput and treat results as a smoke/baseline, not capacity planning. The
> test exercises the API read path only; `POST /api/resume/analyze` is deliberately excluded so
> load runs don't bill Azure OpenAI / Document Intelligence.

### Run it locally (same assets, no ADO)

```bash
az login && az account set --subscription 31a21eaa-42db-48df-a536-821e6d0cf991
az extension add --name load

# Provision (idempotent)
az deployment sub create --location westus3 \
  --template-file infra/load-testing/bicep/main.bicep

# Grant yourself the data-plane role once
az role assignment create --assignee $(az ad signed-in-user show --query id -o tsv) \
  --role "Load Test Owner" \
  --scope $(az group show -n rg-cvextract-loadtest --query id -o tsv)

# Create/update + run the test against the dev API
# (testPlan is read from the config file and resolved relative to it)
az load test create --load-test-resource lt-cvextract -g rg-cvextract-loadtest \
  --test-id cvextract-api-load \
  --load-test-config-file infra/load-testing/tests/loadtest-config.yaml \
  --env apiHost=<api-host>.azurewebsites.net protocol=https
az load test-run create --load-test-resource lt-cvextract -g rg-cvextract-loadtest \
  --test-id cvextract-api-load --test-run-id run-local-$(date +%s)
```

(Use `az load test update` on subsequent runs, or just rerun the pipeline.)

You can also open `tests/cvextract-api.jmx` in JMeter and run it against
`http://localhost:5218` by setting `apiHost=localhost`, `protocol=http` (and a port via the HTTP
Request Defaults) — the env-var defaults are built into the plan.

---

## Cost & teardown

Azure Load Testing bills per **virtual-user-hour** (the first 50 VUH each month are free); the
resource itself costs nothing while idle. Default pipeline run ≈ 20 users × 2.5 min ≈ **0.8 VUH**.

```bash
az group delete --name rg-cvextract-loadtest --yes --no-wait
```
