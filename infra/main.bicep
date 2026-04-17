// =============================================================================
// DualWriteMapper — Infrastructure Orchestrator
// Deploys: App Insights, Cosmos DB (NoSQL), Key Vault, Static Web App
// Deploy via: azd up  OR  az deployment group create
// =============================================================================

targetScope = 'resourceGroup'

// ---------------------------------------------------------------------------
// Parameters
// ---------------------------------------------------------------------------

@description('Short prefix applied to all resource names (e.g. "dwm-dev")')
@minLength(3)
@maxLength(12)
param resourcePrefix string

@description('Azure region for most resources')
param location string = resourceGroup().location

@description('SWA region — limited availability, override if needed')
param swaLocation string = 'eastus2'

@description('Environment tag (dev | staging | prod)')
@allowed(['dev', 'staging', 'prod'])
param environment string = 'dev'

@description('Cosmos DB capacity mode')
@allowed(['Serverless', 'Provisioned'])
param cosmosCapacityMode string = 'Serverless'

@description('Static Web App SKU')
@allowed(['Free', 'Standard'])
param swaSku string = 'Standard'

@description('Entra ID tenant ID')
param tenantId string = subscription().tenantId

@description('App Registration client ID for the API / SWA')
param apiClientId string

@description('F&O base URL, e.g. https://contoso.operations.dynamics.com')
param foBaseUrl string

@description('Dataverse org URL, e.g. https://contoso.crm.dynamics.com')
param dvOrgUrl string

@description('Object IDs of admins/pipelines that need Key Vault Secrets Officer')
param kvAdminObjectIds array = []

// ---------------------------------------------------------------------------
// Variables
// ---------------------------------------------------------------------------

var tags = {
  environment: environment
  project: 'DualWriteMapper'
  managedBy: 'Bicep'
}

// ---------------------------------------------------------------------------
// Modules
// ---------------------------------------------------------------------------

module appInsights 'modules/appinsights.bicep' = {
  name: 'appInsightsDeploy'
  params: {
    resourcePrefix: resourcePrefix
    location: location
    tags: tags
  }
}

module cosmosDb 'modules/cosmosdb.bicep' = {
  name: 'cosmosDbDeploy'
  params: {
    resourcePrefix: resourcePrefix
    location: location
    tags: tags
    capacityMode: cosmosCapacityMode
  }
}

module keyVault 'modules/keyvault.bicep' = {
  name: 'keyVaultDeploy'
  params: {
    resourcePrefix: resourcePrefix
    location: location
    tags: tags
    tenantId: tenantId
    adminObjectIds: kvAdminObjectIds
  }
}

module staticWebApp 'modules/staticwebapp.bicep' = {
  name: 'staticWebAppDeploy'
  params: {
    resourcePrefix: resourcePrefix
    location: swaLocation
    tags: tags
    sku: swaSku
    appInsightsConnectionString: appInsights.outputs.connectionString
    cosmosEndpoint: cosmosDb.outputs.cosmosEndpoint
    keyVaultUri: keyVault.outputs.keyVaultUri
    foBaseUrl: foBaseUrl
    dvOrgUrl: dvOrgUrl
    tenantId: tenantId
    apiClientId: apiClientId
  }
}

// ---------------------------------------------------------------------------
// RBAC: Grant Static Web App's Managed Identity access to Key Vault secrets
// ---------------------------------------------------------------------------

var kvSecretsUserRoleId = '4633458b-17de-408a-b874-0445c86b69e6'

resource swaKeyVaultSecretsUser 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  name: guid(keyVault.outputs.keyVaultId, staticWebApp.outputs.staticWebAppPrincipalId, kvSecretsUserRoleId)
  scope: resourceGroup()
  properties: {
    roleDefinitionId: subscriptionResourceId('Microsoft.Authorization/roleDefinitions', kvSecretsUserRoleId)
    principalId: staticWebApp.outputs.staticWebAppPrincipalId
    principalType: 'ServicePrincipal'
  }
}

// ---------------------------------------------------------------------------
// RBAC: Grant Static Web App's Managed Identity Cosmos DB Data Contributor
// Cosmos DB built-in role assignments must be done via az cli post-deploy.
// See docs/setup.md — Step: "Assign Cosmos DB Data Contributor role"
//
//   az cosmosdb sql role assignment create \
//     --account-name <cosmos-name> \
//     --resource-group <rg> \
//     --role-definition-id 00000000-0000-0000-0000-000000000002 \
//     --principal-id <swa-managed-identity-principal-id> \
//     --scope /subscriptions/<sub>/resourceGroups/<rg>/providers/Microsoft.DocumentDB/databaseAccounts/<cosmos-name>
// ---------------------------------------------------------------------------

// ---------------------------------------------------------------------------
// Outputs
// ---------------------------------------------------------------------------

output appInsightsName string = appInsights.outputs.appInsightsName
output appInsightsConnectionString string = appInsights.outputs.connectionString
output cosmosAccountName string = cosmosDb.outputs.cosmosAccountName
output cosmosEndpoint string = cosmosDb.outputs.cosmosEndpoint
output keyVaultName string = keyVault.outputs.keyVaultName
output keyVaultUri string = keyVault.outputs.keyVaultUri
output staticWebAppName string = staticWebApp.outputs.staticWebAppName
output staticWebAppUrl string = staticWebApp.outputs.staticWebAppUrl
output staticWebAppPrincipalId string = staticWebApp.outputs.staticWebAppPrincipalId
output deploymentToken string = staticWebApp.outputs.staticWebAppDeploymentToken
