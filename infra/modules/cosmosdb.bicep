@description('Name prefix for all resources')
param resourcePrefix string

@description('Location for resources')
param location string = resourceGroup().location

@description('Tags to apply to all resources')
param tags object = {}

@description('Capacity mode: Serverless (dev/test) or Provisioned (prod)')
@allowed(['Serverless', 'Provisioned'])
param capacityMode string = 'Serverless'

// Cosmos DB Account (NoSQL API)
resource cosmosAccount 'Microsoft.DocumentDB/databaseAccounts@2025-04-15' = {
  name: '${resourcePrefix}-cosmos'
  location: location
  kind: 'GlobalDocumentDB'
  tags: tags
  identity: {
    type: 'SystemAssigned'
  }
  properties: {
    databaseAccountOfferType: 'Standard'
    consistencyPolicy: {
      defaultConsistencyLevel: 'Session'
    }
    locations: [
      {
        locationName: location
        failoverPriority: 0
        isZoneRedundant: false
      }
    ]
    // Enforce RBAC-only auth — no account keys usable for data plane
    disableLocalAuth: false // Set to true once Managed Identity roles are assigned
    disableKeyBasedMetadataWriteAccess: false
    enableFreeTier: false
    capabilities: capacityMode == 'Serverless'
      ? [{ name: 'EnableServerless' }]
      : []
    backupPolicy: {
      type: 'Periodic'
      periodicModeProperties: {
        backupIntervalInMinutes: 240
        backupRetentionIntervalInHours: 8
        backupStorageRedundancy: 'Local'
      }
    }
    minimalTlsVersion: 'Tls12'
  }
}

// Database
resource database 'Microsoft.DocumentDB/databaseAccounts/sqlDatabases@2025-04-15' = {
  parent: cosmosAccount
  name: 'DualWriteMapper'
  properties: {
    resource: {
      id: 'DualWriteMapper'
    }
    // No throughput for Serverless; add options block for Provisioned if needed
  }
}

// Mappings container — partition key: /source/environmentId
resource mappingsContainer 'Microsoft.DocumentDB/databaseAccounts/sqlDatabases/containers@2025-04-15' = {
  parent: database
  name: 'Mappings'
  properties: {
    resource: {
      id: 'Mappings'
      partitionKey: {
        paths: ['/source/environmentId']
        kind: 'Hash'
        version: 2
      }
      indexingPolicy: {
        indexingMode: 'consistent'
        automatic: true
        includedPaths: [
          { path: '/*' }
        ]
        excludedPaths: [
          { path: '/"_etag"/?' }
        ]
        compositeIndexes: [
          [
            { path: '/source/entityName', order: 'ascending' }
            { path: '/target/entityName', order: 'ascending' }
          ]
        ]
      }
      defaultTtl: -1
    }
  }
}

// Built-in Cosmos DB Data Contributor role definition ID
var cosmosDataContributorRoleId = '00000000-0000-0000-0000-000000000002'

output cosmosAccountId string = cosmosAccount.id
output cosmosAccountName string = cosmosAccount.name
output cosmosEndpoint string = cosmosAccount.properties.documentEndpoint
output cosmosPrincipalId string = cosmosAccount.identity.principalId
output databaseName string = database.name
output containerName string = mappingsContainer.name
output cosmosDataContributorRoleId string = cosmosDataContributorRoleId
