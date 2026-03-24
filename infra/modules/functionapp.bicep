@description('Function App name')
param functionAppName string

@description('App Service Plan name')
param appServicePlanName string

@description('Deployment location')
param location string

@description('Storage account name')
param storageAccountName string

@description('Storage account key')
@secure()
param storageAccountKey string

@description('App Insights connection string')
param appInsightsConnectionString string

@description('Cosmos DB connection string')
@secure()
param cosmosConnectionString string

@description('Search provider')
param searchProvider string

@description('Azure OpenAI API key')
@secure()
param openAiApiKey string

@description('Azure OpenAI endpoint')
param azureOpenAiEndpoint string = ''

resource appServicePlan 'Microsoft.Web/serverfarms@2023-12-01' = {
  name: appServicePlanName
  location: location
  sku: {
    name: 'Y1'
    tier: 'Dynamic'
  }
  properties: {
    reserved: false
  }
}

resource functionApp 'Microsoft.Web/sites@2023-12-01' = {
  name: functionAppName
  location: location
  kind: 'functionapp'
  properties: {
    serverFarmId: appServicePlan.id
    siteConfig: {
      netFrameworkVersion: 'v8.0'
      appSettings: [
        { name: 'AzureWebJobsStorage', value: 'DefaultEndpointsProtocol=https;AccountName=${storageAccountName};AccountKey=${storageAccountKey};EndpointSuffix=core.windows.net' }
        { name: 'FUNCTIONS_EXTENSION_VERSION', value: '~4' }
        { name: 'FUNCTIONS_WORKER_RUNTIME', value: 'dotnet-isolated' }
        { name: 'APPLICATIONINSIGHTS_CONNECTION_STRING', value: appInsightsConnectionString }
        { name: 'CosmosDb__ConnectionString', value: cosmosConnectionString }
        { name: 'CosmosDb__DatabaseName', value: 'ProductDiscoveryChat' }
        { name: 'Search__Provider', value: searchProvider }
        { name: 'AzureOpenAI__ApiKey', value: openAiApiKey }
        { name: 'AzureOpenAI__Endpoint', value: azureOpenAiEndpoint }
        { name: 'AzureOpenAI__DeploymentName', value: 'gpt-4o-mini' }
        { name: 'AzureOpenAI__CredentialMode', value: empty(openAiApiKey) ? 'DefaultAzureCredential' : 'ApiKey' }
      ]
    }
    httpsOnly: true
  }
}

output functionAppUrl string = 'https://${functionApp.properties.defaultHostName}'
