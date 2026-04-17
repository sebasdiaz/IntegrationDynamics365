using '../main.bicep'

// ---------------------------------------------------------------------------
// Production environment parameters
// Secrets should be injected via pipeline variables, not committed here
// ---------------------------------------------------------------------------

param resourcePrefix = 'dwm-prod'
param environment = 'prod'
param cosmosCapacityMode = 'Provisioned'
param swaSku = 'Standard'

// Entra ID
// param tenantId = '<your-tenant-id>'      // defaults to subscription().tenantId
param apiClientId = '<your-prod-app-registration-client-id>'

// External system URLs
param foBaseUrl = 'https://<your-prod-fo-env>.operations.dynamics.com'
param dvOrgUrl = 'https://<your-prod-org>.crm.dynamics.com'

// Object IDs — pipeline service principal only in prod
param kvAdminObjectIds = [
  // '<pipeline-service-principal-object-id>'
]
