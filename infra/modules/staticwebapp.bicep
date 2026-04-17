@description('Name prefix for all resources')
param resourcePrefix string

@description('Location for resources — SWA has limited region availability')
param location string = 'eastus2'

@description('Tags to apply to all resources')
param tags object = {}

@description('SKU: Free (dev) or Standard (prod — needed for custom auth)')
@allowed(['Free', 'Standard'])
param sku string = 'Standard'

@description('Application Insights connection string')
param appInsightsConnectionString string

@description('Cosmos DB endpoint')
param cosmosEndpoint string

@description('Key Vault URI')
param keyVaultUri string

@description('F&O base URL (e.g. https://contoso.operations.dynamics.com)')
param foBaseUrl string

@description('Dataverse org URL (e.g. https://contoso.crm.dynamics.com)')
param dvOrgUrl string

@description('Entra ID tenant ID')
param tenantId string

@description('App Registration client ID for this SWA/API')
param apiClientId string

// Static Web App with managed Functions backend
resource staticWebApp 'Microsoft.Web/staticSites@2024-04-01' = {
  name: '${resourcePrefix}-swa'
  location: location
  tags: union(tags, { 'azd-service-name': 'web' })
  sku: {
    name: sku
    tier: sku
  }
  identity: {
    type: 'SystemAssigned'
  }
  properties: {
    buildProperties: {
      appLocation: '/src/web'
      apiLocation: '/src/api'
      outputLocation: 'dist'
      skipGithubActionWorkflowGeneration: true
    }
    stagingEnvironmentPolicy: 'Enabled'
    allowConfigFileUpdates: true
    enterpriseGradeCdnStatus: 'Disabled'
  }
}

// App Settings — Key Vault references for secrets, direct values for non-secret config
resource swaAppSettings 'Microsoft.Web/staticSites/config@2024-04-01' = {
  parent: staticWebApp
  name: 'appsettings'
  properties: {
    APPLICATIONINSIGHTS_CONNECTION_STRING: appInsightsConnectionString
    COSMOS_ENDPOINT: cosmosEndpoint
    COSMOS_DATABASE: 'DualWriteMapper'
    COSMOS_CONTAINER_MAPPINGS: 'Mappings'
    FO_BASE_URL: foBaseUrl
    DV_ORG_URL: dvOrgUrl
    TENANT_ID: tenantId
    API_CLIENT_ID: apiClientId
    // Secrets loaded from Key Vault via references at runtime
    FO_CLIENT_ID: '@Microsoft.KeyVault(VaultName=${split(keyVaultUri, '/')[2]};SecretName=fo-client-id)'
    FO_CLIENT_SECRET: '@Microsoft.KeyVault(VaultName=${split(keyVaultUri, '/')[2]};SecretName=fo-client-secret)'
    DV_CLIENT_ID: '@Microsoft.KeyVault(VaultName=${split(keyVaultUri, '/')[2]};SecretName=dv-client-id)'
    DV_CLIENT_SECRET: '@Microsoft.KeyVault(VaultName=${split(keyVaultUri, '/')[2]};SecretName=dv-client-secret)'
  }
}

output staticWebAppId string = staticWebApp.id
output staticWebAppName string = staticWebApp.name
output staticWebAppHostname string = staticWebApp.properties.defaultHostname
output staticWebAppUrl string = 'https://${staticWebApp.properties.defaultHostname}'
output staticWebAppPrincipalId string = staticWebApp.identity.principalId
output staticWebAppDeploymentToken string = staticWebApp.listSecrets().properties.apiKey
