@description('Cosmos DB account name')
param accountName string

@description('Deployment location')
param location string

@description('Database name')
param databaseName string

resource cosmosAccount 'Microsoft.DocumentDB/databaseAccounts@2024-05-15' = {
  name: accountName
  location: location
  kind: 'GlobalDocumentDB'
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
    capabilities: [
      { name: 'EnableServerless' }
    ]
  }
}

resource database 'Microsoft.DocumentDB/databaseAccounts/sqlDatabases@2024-05-15' = {
  parent: cosmosAccount
  name: databaseName
  properties: {
    resource: { id: databaseName }
  }
}

var containers = [
  { name: 'users', partitionKey: '/tenantId' }
  { name: 'sessions', partitionKey: '/userId' }
  { name: 'sessionMessages', partitionKey: '/sessionId' }
  { name: 'sessionSummaries', partitionKey: '/sessionId' }
  { name: 'workflowExecutions', partitionKey: '/workflowInstanceId' }
  { name: 'recommendationAudit', partitionKey: '/userId' }
  { name: 'products', partitionKey: '/category' }
]

resource cosmosContainers 'Microsoft.DocumentDB/databaseAccounts/sqlDatabases/containers@2024-05-15' = [
  for c in containers: {
    parent: database
    name: c.name
    properties: {
      resource: {
        id: c.name
        partitionKey: {
          paths: [c.partitionKey]
          kind: 'Hash'
        }
      }
    }
  }
]

output accountName string = cosmosAccount.name
output connectionString string = cosmosAccount.listConnectionStrings().connectionStrings[0].connectionString
