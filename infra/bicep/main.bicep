// =============================================================================
// CvExtract — root deployment (subscription scope).
// Creates the resource group, then deploys all resources into it.
//
// Deploy:
//   az deployment sub create \
//     --location eastus2 \
//     --template-file infra/bicep/main.bicep \
//     --parameters infra/bicep/main.parameters.json \
//     --parameters sqlAdminPassword='<secret>'
// =============================================================================

targetScope = 'subscription'

@description('Short base name used to compose resource names.')
@minLength(3)
@maxLength(12)
param baseName string = 'cvextract'

@description('Environment discriminator, e.g. dev / test / prod.')
@minLength(2)
@maxLength(6)
param environmentName string = 'dev'

@description('Azure region for all resources. Must support Azure OpenAI, Document Intelligence and Static Web Apps (e.g. westus3).')
param location string = 'westus3'

// ---- SQL ----
@description('Azure SQL administrator login name.')
param sqlAdminLogin string = 'cvadmin'

@description('Azure SQL administrator password. Pass from a pipeline secret / Key Vault — never hardcode.')
@secure()
param sqlAdminPassword string

// ---- Azure OpenAI ----
@description('Azure OpenAI deployment (alias) name the app calls. Maps to AzureOpenAI:DeploymentName.')
param openAiDeploymentName string = 'gpt-4o'

@description('Azure OpenAI model name to deploy.')
param openAiModelName string = 'gpt-4o'

@description('Model version. Leave empty to use the region default for the model.')
param openAiModelVersion string = '2024-11-20'

@description('Deployment SKU: Standard or GlobalStandard (model/region dependent).')
@allowed([ 'Standard', 'GlobalStandard', 'DataZoneStandard' ])
param openAiSkuName string = 'Standard'

@description('Deployment capacity in units of 1,000 tokens-per-minute.')
@minValue(1)
param openAiCapacity int = 10

// ---- Hosting ----
@description('Provision App Service (API) + Static Web App (frontend).')
param deployHosting bool = true

@description('Linux runtime stack for the API App Service.')
param apiLinuxFxVersion string = 'DOTNETCORE|10.0'

@description('App Service plan SKU. Use F1 (Free) on subscriptions without dedicated VM quota.')
@allowed([ 'F1', 'D1', 'B1', 'B2', 'S1', 'P1v3' ])
param appServicePlanSku string = 'F1'

@description('Region for the App Service plan + API (App Service quota is regional; e.g. westcentralus).')
param hostingLocation string = 'westcentralus'

@description('Region for the Static Web App. Must be a SWA-supported region (e.g. westus2, centralus, eastus2).')
param staticWebAppLocation string = 'westus2'

@description('Optional custom domain for the Static Web App (e.g. cvextract.thiruapps.com). Empty to skip. Requires a CNAME pointing to the SWA default hostname.')
param staticWebAppCustomDomain string = ''

@description('Match threshold (0-100) written to the API app settings.')
param matchThreshold int = 60

var resourceGroupName = 'rg-${baseName}-${environmentName}'

resource rg 'Microsoft.Resources/resourceGroups@2024-03-01' = {
  name: resourceGroupName
  location: location
  tags: {
    application: baseName
    environment: environmentName
    managedBy: 'bicep'
  }
}

module resources 'resources.bicep' = {
  scope: rg
  name: 'cvextract-resources'
  params: {
    baseName: baseName
    environmentName: environmentName
    location: location
    sqlAdminLogin: sqlAdminLogin
    sqlAdminPassword: sqlAdminPassword
    openAiDeploymentName: openAiDeploymentName
    openAiModelName: openAiModelName
    openAiModelVersion: openAiModelVersion
    openAiSkuName: openAiSkuName
    openAiCapacity: openAiCapacity
    deployHosting: deployHosting
    apiLinuxFxVersion: apiLinuxFxVersion
    appServicePlanSkuName: appServicePlanSku
    hostingLocation: hostingLocation
    staticWebAppLocation: staticWebAppLocation
    staticWebAppCustomDomain: staticWebAppCustomDomain
    matchThreshold: matchThreshold
  }
}

output resourceGroup string = rg.name
output sqlServerFqdn string = resources.outputs.sqlServerFqdn
output sqlDatabaseName string = resources.outputs.sqlDatabaseName
output documentIntelligenceEndpoint string = resources.outputs.documentIntelligenceEndpoint
output azureOpenAiEndpoint string = resources.outputs.azureOpenAiEndpoint
output azureOpenAiDeploymentName string = resources.outputs.azureOpenAiDeploymentName
output apiUrl string = resources.outputs.apiUrl
output frontendUrl string = resources.outputs.frontendUrl
