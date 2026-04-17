using '../main.bicep'

// ---------------------------------------------------------------------------
// Development environment parameters
// Replace placeholder values with your actual environment details
// ---------------------------------------------------------------------------

param resourcePrefix = 'dwm-dev'
param environment = 'dev'
param cosmosCapacityMode = 'Serverless'
param swaSku = 'Standard'

// Entra ID
// param tenantId = '<your-tenant-id>'      // defaults to subscription().tenantId
param apiClientId = '<your-app-registration-client-id>'

// External system URLs
param foBaseUrl = 'https://<your-fo-env>.operations.dynamics.com'
param dvOrgUrl = 'https://<your-org>.crm.dynamics.com'

// Object IDs of users/service principals that need Key Vault Secrets Officer
// (e.g. your developer AAD object ID, deploy pipeline service principal)
param kvAdminObjectIds = [
  // '<your-aad-object-id>'
]
