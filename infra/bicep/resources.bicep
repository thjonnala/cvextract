// =============================================================================
// CvExtract — all resources (resource-group scope).
// Provisions: Azure SQL, Document Intelligence, Azure OpenAI (+ deployment),
// and optionally App Service (API) + Static Web App (frontend).
// =============================================================================

@minLength(3)
@maxLength(12)
param baseName string

@minLength(2)
@maxLength(6)
param environmentName string

param location string

param sqlAdminLogin string
@secure()
param sqlAdminPassword string

param openAiDeploymentName string
param openAiModelName string
param openAiModelVersion string
param openAiSkuName string
param openAiCapacity int

param deployHosting bool
param apiLinuxFxVersion string
param appServicePlanSkuName string
param hostingLocation string
param staticWebAppLocation string
param staticWebAppCustomDomain string
param matchThreshold int

// Deterministic, globally-unique-ish suffix for names that must be unique.
// Includes location so a region change yields fresh names (avoids collisions with
// soft-deleted Cognitive Services accounts left by a prior failed deployment).
var suffix = take(uniqueString(subscription().id, baseName, environmentName, location), 6)
var prefix = '${baseName}-${environmentName}'

var sqlServerName = toLower('sql-${prefix}-${suffix}')
var sqlDatabaseName = baseName
var docIntelName = toLower('di-${prefix}-${suffix}')
var openAiName = toLower('oai-${prefix}-${suffix}')
var planName = 'plan-${prefix}'
var apiAppName = toLower('app-${baseName}-api-${environmentName}-${suffix}')
var swaName = toLower('swa-${baseName}-${environmentName}-${suffix}')

var commonTags = {
  application: baseName
  environment: environmentName
  managedBy: 'bicep'
}

// -----------------------------------------------------------------------------
// Azure SQL
// -----------------------------------------------------------------------------
resource sqlServer 'Microsoft.Sql/servers@2023-08-01-preview' = {
  name: sqlServerName
  location: location
  tags: commonTags
  properties: {
    administratorLogin: sqlAdminLogin
    administratorLoginPassword: sqlAdminPassword
    version: '12.0'
    minimalTlsVersion: '1.2'
    publicNetworkAccess: 'Enabled'
  }
}

resource sqlDatabase 'Microsoft.Sql/servers/databases@2023-08-01-preview' = {
  parent: sqlServer
  name: sqlDatabaseName
  location: location
  tags: commonTags
  sku: {
    name: 'Basic'
    tier: 'Basic'
  }
  properties: {
    maxSizeBytes: 2147483648 // 2 GB
    collation: 'SQL_Latin1_General_CP1_CI_AS'
  }
}

// Allow other Azure services (e.g. the App Service) to reach the server.
resource sqlAllowAzure 'Microsoft.Sql/servers/firewallRules@2023-08-01-preview' = {
  parent: sqlServer
  name: 'AllowAllAzureIps'
  properties: {
    startIpAddress: '0.0.0.0'
    endIpAddress: '0.0.0.0'
  }
}

var sqlConnectionString = 'Server=tcp:${sqlServer.properties.fullyQualifiedDomainName},1433;Initial Catalog=${sqlDatabaseName};Persist Security Info=False;User ID=${sqlAdminLogin};Password=${sqlAdminPassword};MultipleActiveResultSets=False;Encrypt=True;TrustServerCertificate=False;Connection Timeout=30;'

// -----------------------------------------------------------------------------
// Azure AI Document Intelligence (Cognitive Services, kind=FormRecognizer)
// -----------------------------------------------------------------------------
resource docIntel 'Microsoft.CognitiveServices/accounts@2024-10-01' = {
  name: docIntelName
  location: location
  tags: commonTags
  kind: 'FormRecognizer'
  sku: {
    name: 'S0'
  }
  identity: {
    type: 'SystemAssigned'
  }
  properties: {
    customSubDomainName: docIntelName
    publicNetworkAccess: 'Enabled'
  }
}

// -----------------------------------------------------------------------------
// Azure OpenAI (Cognitive Services, kind=OpenAI) + model deployment
// -----------------------------------------------------------------------------
resource openAi 'Microsoft.CognitiveServices/accounts@2024-10-01' = {
  name: openAiName
  location: location
  tags: commonTags
  kind: 'OpenAI'
  sku: {
    name: 'S0'
  }
  identity: {
    type: 'SystemAssigned'
  }
  properties: {
    customSubDomainName: openAiName
    publicNetworkAccess: 'Enabled'
  }
}

// Include "version" only when one is supplied; otherwise the region default is used.
var openAiModel = empty(openAiModelVersion)
  ? {
      format: 'OpenAI'
      name: openAiModelName
    }
  : {
      format: 'OpenAI'
      name: openAiModelName
      version: openAiModelVersion
    }

resource openAiDeployment 'Microsoft.CognitiveServices/accounts/deployments@2024-10-01' = {
  parent: openAi
  name: openAiDeploymentName
  sku: {
    name: openAiSkuName
    capacity: openAiCapacity
  }
  properties: {
    model: openAiModel
    versionUpgradeOption: 'OnceNewDefaultVersionAvailable'
  }
}

// -----------------------------------------------------------------------------
// Hosting: App Service Plan + API App Service + Static Web App (frontend)
// -----------------------------------------------------------------------------
var planSkuTier = {
  F1: 'Free'
  D1: 'Shared'
  B1: 'Basic'
  B2: 'Basic'
  S1: 'Standard'
  P1v3: 'PremiumV3'
}[appServicePlanSkuName]

// Free (F1) / Shared (D1) tiers run on shared infrastructure (no VM quota) and don't support Always On.
var apiAlwaysOn = appServicePlanSkuName != 'F1' && appServicePlanSkuName != 'D1'

resource plan 'Microsoft.Web/serverfarms@2023-12-01' = if (deployHosting) {
  name: planName
  location: hostingLocation
  tags: commonTags
  kind: 'linux'
  sku: {
    name: appServicePlanSkuName
    tier: planSkuTier
  }
  properties: {
    reserved: true // required for Linux
  }
}

// Provisioned first so the API can be configured with its public origin for CORS.
resource staticWebApp 'Microsoft.Web/staticSites@2023-12-01' = if (deployHosting) {
  name: swaName
  location: staticWebAppLocation
  tags: commonTags
  sku: {
    name: 'Free'
    tier: 'Free'
  }
  properties: {
    // App is deployed separately (SWA CLI / ADO task) using the deployment token.
    allowConfigFileUpdates: true
  }
}

// Optional custom domain. Requires a CNAME (subdomain) pointing to the SWA default
// hostname so Azure can validate ownership and issue a managed TLS certificate.
resource staticWebAppDomain 'Microsoft.Web/staticSites/customDomains@2023-12-01' = if (deployHosting && !empty(staticWebAppCustomDomain)) {
  name: '${swaName}/${staticWebAppCustomDomain}'
  properties: {
    validationMethod: 'cname-delegation'
  }
  dependsOn: [ staticWebApp ]
}

var frontendOrigin = deployHosting ? 'https://${staticWebApp!.properties.defaultHostname}' : ''
var customDomainOrigin = (deployHosting && !empty(staticWebAppCustomDomain)) ? 'https://${staticWebAppCustomDomain}' : ''
var extraCorsSettings = empty(customDomainOrigin) ? [] : [
  { name: 'Cors__AllowedOrigins__1', value: customDomainOrigin }
]

resource apiApp 'Microsoft.Web/sites@2023-12-01' = if (deployHosting) {
  name: apiAppName
  location: hostingLocation
  tags: commonTags
  kind: 'app,linux'
  identity: {
    type: 'SystemAssigned'
  }
  properties: {
    serverFarmId: plan!.id
    httpsOnly: true
    siteConfig: {
      linuxFxVersion: apiLinuxFxVersion
      alwaysOn: apiAlwaysOn
      ftpsState: 'Disabled'
      minTlsVersion: '1.2'
      http20Enabled: true
      appSettings: concat([
        { name: 'ASPNETCORE_ENVIRONMENT', value: 'Production' }
        { name: 'Database__Provider', value: 'SqlServer' }
        { name: 'AzureSql__ConnectionString', value: sqlConnectionString }
        { name: 'DocumentIntelligence__Endpoint', value: docIntel.properties.endpoint }
        { name: 'DocumentIntelligence__ApiKey', value: docIntel.listKeys().key1 }
        { name: 'DocumentIntelligence__ModelId', value: 'prebuilt-read' }
        { name: 'AzureOpenAI__Endpoint', value: openAi.properties.endpoint }
        { name: 'AzureOpenAI__ApiKey', value: openAi.listKeys().key1 }
        { name: 'AzureOpenAI__DeploymentName', value: openAiDeployment.name }
        { name: 'Scoring__MatchThreshold', value: string(matchThreshold) }
        { name: 'Features__UseMockServices', value: 'false' }
        { name: 'Cors__AllowedOrigins__0', value: frontendOrigin }
      ], extraCorsSettings)
    }
  }
}

// -----------------------------------------------------------------------------
// Outputs (no secrets emitted).
// -----------------------------------------------------------------------------
output sqlServerFqdn string = sqlServer.properties.fullyQualifiedDomainName
output sqlDatabaseName string = sqlDatabaseName
output documentIntelligenceEndpoint string = docIntel.properties.endpoint
output documentIntelligenceName string = docIntel.name
output azureOpenAiEndpoint string = openAi.properties.endpoint
output azureOpenAiName string = openAi.name
output azureOpenAiDeploymentName string = openAiDeployment.name
output apiUrl string = deployHosting ? 'https://${apiApp!.properties.defaultHostName}' : ''
output apiAppName string = deployHosting ? apiApp!.name : ''
output frontendUrl string = frontendOrigin
output staticWebAppName string = deployHosting ? staticWebApp!.name : ''
