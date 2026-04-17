@description('Name prefix for all resources')
param resourcePrefix string

@description('Location for resources')
param location string = resourceGroup().location

@description('Tags to apply to all resources')
param tags object = {}

@description('Tenant ID for Key Vault')
param tenantId string = subscription().tenantId

@description('Object IDs of principals that need Key Vault Secrets Officer role (e.g., deploying user/pipeline)')
param adminObjectIds array = []

// Key Vault with RBAC authorization model
resource keyVault 'Microsoft.KeyVault/vaults@2024-11-01' = {
  name: '${resourcePrefix}-kv'
  location: location
  tags: tags
  properties: {
    tenantId: tenantId
    sku: {
      family: 'A'
      name: 'standard'
    }
    // RBAC model — access policies are ignored when this is true
    enableRbacAuthorization: true
    enableSoftDelete: true
    softDeleteRetentionInDays: 7
    enablePurgeProtection: false  // Set true for prod
    enabledForTemplateDeployment: true
    publicNetworkAccess: 'Enabled'
  }
}

// Role: Key Vault Secrets Officer (for deploy pipeline / admin users)
var secretsOfficerRoleId = 'b86a8fe4-44ce-4948-aee5-eccb2c155cd7'

resource adminSecretsOfficerAssignments 'Microsoft.Authorization/roleAssignments@2022-04-01' = [
  for objectId in adminObjectIds: {
    scope: keyVault
    name: guid(keyVault.id, objectId, secretsOfficerRoleId)
    properties: {
      roleDefinitionId: subscriptionResourceId('Microsoft.Authorization/roleDefinitions', secretsOfficerRoleId)
      principalId: objectId
      principalType: 'ServicePrincipal'
    }
  }
]

// Role assignment function for granting Secrets User to Functions/SWA identity
// Called from main.bicep after other resources are created
output keyVaultId string = keyVault.id
output keyVaultName string = keyVault.name
output keyVaultUri string = keyVault.properties.vaultUri
output secretsOfficerRoleId string = secretsOfficerRoleId
