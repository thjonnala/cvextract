// =============================================================================
// CvExtract — Azure App Testing (Azure Load Testing) provisioning.
// Subscription scope: creates the load-testing resource group, then the
// Microsoft.LoadTestService/loadtests resource inside it.
//
// Deploy:
//   az deployment sub create \
//     --location westus3 \
//     --template-file infra/load-testing/bicep/main.bicep
// =============================================================================

targetScope = 'subscription'

@description('Short base name used to compose resource names.')
@minLength(3)
@maxLength(12)
param baseName string = 'cvextract'

@description('Azure region for the load testing resource. Must support Azure Load Testing (e.g. westus3, westus2, eastus).')
param location string = 'westus3'

@description('Optional: object id of a principal (e.g. the ADO service connection SP) to grant the Load Test Contributor data-plane role. Empty to skip.')
param loadTestContributorPrincipalId string = ''

var resourceGroupName = 'rg-${baseName}-loadtest'

resource rg 'Microsoft.Resources/resourceGroups@2024-03-01' = {
  name: resourceGroupName
  location: location
  tags: {
    application: baseName
    purpose: 'load-testing'
    managedBy: 'bicep'
  }
}

module loadTest 'loadtest.bicep' = {
  scope: rg
  name: 'cvextract-loadtest-resources'
  params: {
    baseName: baseName
    location: location
    loadTestContributorPrincipalId: loadTestContributorPrincipalId
  }
}

output resourceGroup string = rg.name
output loadTestResourceName string = loadTest.outputs.loadTestResourceName
output dataPlaneUri string = loadTest.outputs.dataPlaneUri
