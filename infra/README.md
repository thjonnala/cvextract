# CvExtract — Infrastructure (Bicep + Azure DevOps)

Provisions everything the app needs in Azure and (optionally) builds & deploys the app.

| Resource | Bicep type | Notes |
|----------|-----------|-------|
| Resource group | `Microsoft.Resources/resourceGroups` | `rg-cvextract-<env>` |
| Azure SQL server + database | `Microsoft.Sql/servers(/databases)` | Basic tier; `AllowAllAzureIps` firewall rule |
| Document Intelligence | `Microsoft.CognitiveServices/accounts` (kind `FormRecognizer`) | SKU `S0` |
| Azure OpenAI + deployment | `Microsoft.CognitiveServices/accounts` (kind `OpenAI`) | model deployment `gpt-5.4-mini` (parameterized) |
| App Service plan + API | `Microsoft.Web/serverfarms`, `Microsoft.Web/sites` | Linux B1; app settings wired to the resources above |
| Static Web App (frontend) | `Microsoft.Web/staticSites` | Free tier |

```
infra/
├── bicep/
│   ├── main.bicep              # subscription scope: creates RG, calls resources.bicep
│   ├── resources.bicep         # all resources (RG scope)
│   └── main.parameters.json    # non-secret defaults (password passed at deploy time)
├── pipelines/
│   ├── azure-pipelines-infra.yml   # provisioning (primary)
│   └── azure-pipelines-app.yml     # build & deploy the app (optional)
├── load-testing/                   # Azure App Testing (Load Testing) — see load-testing/README.md
└── README.md
```

- **Target ADO**: https://dev.azure.com/thjonnala/cvextract
- **Target subscription**: `31a21eaa-42db-48df-a536-821e6d0cf991`

> ⚠️ The OpenAI model name/version/SKU are **parameters**. `gpt-5.4-mini` is set as the default.
> If that model or its default version isn't available in **East US 2** with the `GlobalStandard`
> SKU, override `openAiModelName` / `openAiModelVersion` / `openAiSkuName` (in `main.parameters.json`
> or as pipeline `--parameters`). Check availability with:
> `az cognitiveservices model list -l eastus2 --query "[?model.name=='gpt-5.4-mini']"`.

---

## One-time setup in Azure DevOps

### 1. Get the code into the ADO repo
This folder must live in a Git repo that ADO can build. Either:
- push this repository to **Azure Repos** in the `cvextract` project, **or**
- connect the pipeline to your GitHub repo via a GitHub service connection.

### 2. Create an ARM service connection
**Project settings → Service connections → New → Azure Resource Manager** (Workload identity
federation recommended). Scope it to subscription `31a21eaa-42db-48df-a536-821e6d0cf991`. Note the
**connection name** you choose. The service principal needs **Contributor** (and, to deploy app
settings with keys, it already has enough) on the subscription or target resource group.

### 3. Create the variable group
**Pipelines → Library → + Variable group** named **`cvextract-infra`** with:

| Variable | Value | Secret |
|----------|-------|--------|
| `azureServiceConnection` | the service connection name from step 2 | no |
| `sqlAdminPassword` | a strong SQL admin password | **yes** 🔒 |

### 4. Create the environments + prod approval gate
**Pipelines → Environments → New** → create `cvextract-dev`, `cvextract-test`, and `cvextract-prod`.
Both pipelines reference `environment: cvextract-<environmentName>`, so the gate is enforced on the
**Deploy / DeployApi / DeployFrontend** stages automatically.

To require sign-off before anything is provisioned/deployed to **prod**:
1. Open the **`cvextract-prod`** environment → **⋮ → Approvals and checks → +**.
2. Add **Approvals**, list the approver(s), optionally set a timeout and "approvers can't approve
   their own runs", then **Create**.
3. (Optional, recommended for prod) also add a **Business Hours** check or a **Branch control**
   check that restricts deploys to `main`.

Now any run with `environmentName = prod` pauses at the deploy stage until an approver signs off;
`dev`/`test` runs (different environments) proceed without a gate.

### 5. Create the pipelines
**Pipelines → New pipeline →** select the repo **→ Existing Azure Pipelines YAML file**:
- Provisioning: `/infra/pipelines/azure-pipelines-infra.yml`
- App deploy (optional): `/infra/pipelines/azure-pipelines-app.yml`

---

## Run it

1. Run the **infra** pipeline. Pick `environmentName` (default `dev`) and `location` (default
   `eastus2`). It runs a **what-if** preview, then `az deployment sub create`. Deployment outputs
   (endpoints, API URL, frontend URL) are printed at the end.
2. The SQL schema is created/seeded automatically by the API at first start (EF Core migrations run
   on startup when `Database:Provider = SqlServer`). To seed manually instead, run
   [`backend/db/seed.sql`](../backend/db/seed.sql).
3. (Optional) Run the **app** pipeline to build and deploy the API + frontend. It discovers the
   provisioned resource names by tag, so there's nothing to copy by hand.

### Deploy locally instead of via ADO (same Bicep)
```bash
az login
az account set --subscription 31a21eaa-42db-48df-a536-821e6d0cf991
az deployment sub create \
  --location eastus2 \
  --template-file infra/bicep/main.bicep \
  --parameters infra/bicep/main.parameters.json \
  --parameters sqlAdminPassword='<strong-password>'
```
Preview first with `az deployment sub what-if ...` (same args).

---

## Security notes
- **No secrets are in source.** `sqlAdminPassword` comes from the secret variable group (or CLI at
  deploy time). Keys are read from the provisioned resources at deploy time via `listKeys()`.
- App settings currently carry the keys/connection string directly (fine for dev). For production,
  switch them to **Key Vault references** and grant the App Service's managed identity access — the
  API code already supports swapping API-key auth for Managed Identity in the service layer.
- The SQL firewall opens only to Azure services (`0.0.0.0` rule). Add your client IP to connect from
  a workstation.

## Teardown
```bash
az group delete --name rg-cvextract-dev --yes --no-wait
```
> Cognitive Services accounts soft-delete. To fully remove (and free the name) purge them:
> `az cognitiveservices account purge -l eastus2 -g rg-cvextract-dev -n <account-name>`.
