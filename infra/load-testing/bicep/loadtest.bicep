// =============================================================================
// Azure App Testing (Azure Load Testing) resource — resource-group scope.
// Billing is per virtual-user-hour; the resource itself has no idle cost.
// =============================================================================

@description('Short base name used to compose resource names.')
param baseName string

@description('Azure region for the load testing resource.')
param location string = resourceGroup().location

@description('Optional: object id of a principal to grant Load Test Contributor on the resource. Empty to skip.')
param loadTestContributorPrincipalId string = ''

resource loadTest 'Microsoft.LoadTestService/loadtests@2022-12-01' = {
  name: 'lt-${baseName}'
  location: location
  identity: {
    type: 'SystemAssigned' // lets the resource read Key Vault secrets later if needed
  }
  tags: {
    application: baseName
    managedBy: 'bicep'
  }
  properties: {
    description: 'Azure App Testing (Load Testing) for the CvExtract API'
  }
}

// Data-plane role required to create and run tests — ARM Contributor is NOT enough.
var loadTestContributorRoleId = '749a398d-560b-491b-bb21-08924219302e' // Load Test Contributor

resource loadTestContributor 'Microsoft.Authorization/roleAssignments@2022-04-01' = if (!empty(loadTestContributorPrincipalId)) {
  name: guid(loadTest.id, loadTestContributorPrincipalId, loadTestContributorRoleId)
  scope: loadTest
  properties: {
    roleDefinitionId: subscriptionResourceId('Microsoft.Authorization/roleDefinitions', loadTestContributorRoleId)
    principalId: loadTestContributorPrincipalId
    principalType: 'ServicePrincipal'
  }
}

output loadTestResourceName string = loadTest.name
output dataPlaneUri string = loadTest.properties.dataPlaneURI
