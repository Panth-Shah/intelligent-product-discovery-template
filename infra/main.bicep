targetScope = 'resourceGroup'

@description('Base name for all resources')
param baseName string = 'proddisc'

@description('Azure region for deployment')
param location string = resourceGroup().location

@description('Azure OpenAI API key (optional, leave empty for managed identity / Azure CLI auth)')
@secure()
param openAiApiKey string = ''

@description('Azure OpenAI endpoint (optional, leave empty to use deterministic fallbacks)')
param azureOpenAiEndpoint string = ''

@description('Search provider to use: CosmosDb or AzureAISearch')
@allowed(['CosmosDb', 'AzureAISearch'])
param searchProvider string = 'CosmosDb'

var uniqueSuffix = uniqueString(resourceGroup().id)
var cosmosAccountName = '${baseName}-cosmos-${uniqueSuffix}'
var functionAppName = '${baseName}-func-${uniqueSuffix}'
var mcpContainerAppName = '${baseName}-mcp-${uniqueSuffix}'
var storageAccountName = replace('${baseName}stor${uniqueSuffix}', '-', '')
var appInsightsName = '${baseName}-insights-${uniqueSuffix}'
var logAnalyticsName = '${baseName}-logs-${uniqueSuffix}'
var appServicePlanName = '${baseName}-plan-${uniqueSuffix}'
var containerRegistryName = replace('${baseName}acr${uniqueSuffix}', '-', '')
var containerEnvName = '${baseName}-cae-${uniqueSuffix}'
var searchServiceName = '${baseName}-search-${uniqueSuffix}'

module cosmosDb 'modules/cosmosdb.bicep' = {
  name: 'cosmosdb'
  params: {
    accountName: cosmosAccountName
    location: location
    databaseName: 'ProductDiscoveryChat'
  }
}

module storage 'modules/storage.bicep' = {
  name: 'storage'
  params: {
    storageAccountName: length(storageAccountName) > 24 ? substring(storageAccountName, 0, 24) : storageAccountName
    location: location
  }
}

module monitoring 'modules/monitoring.bicep' = {
  name: 'monitoring'
  params: {
    appInsightsName: appInsightsName
    logAnalyticsName: logAnalyticsName
    location: location
  }
}

module functionApp 'modules/functionapp.bicep' = {
  name: 'functionApp'
  params: {
    functionAppName: functionAppName
    appServicePlanName: appServicePlanName
    location: location
    storageAccountName: storage.outputs.storageAccountName
    storageAccountKey: storage.outputs.storageAccountKey
    appInsightsConnectionString: monitoring.outputs.appInsightsConnectionString
    cosmosConnectionString: cosmosDb.outputs.connectionString
    searchProvider: searchProvider
    openAiApiKey: openAiApiKey
    azureOpenAiEndpoint: azureOpenAiEndpoint
  }
}

module containerRegistry 'modules/containerregistry.bicep' = {
  name: 'containerRegistry'
  params: {
    registryName: length(containerRegistryName) > 50 ? substring(containerRegistryName, 0, 50) : containerRegistryName
    location: location
  }
}

module containerApp 'modules/containerapp.bicep' = {
  name: 'containerApp'
  params: {
    containerAppName: mcpContainerAppName
    containerEnvName: containerEnvName
    location: location
    logAnalyticsWorkspaceId: monitoring.outputs.logAnalyticsWorkspaceId
    registryLoginServer: containerRegistry.outputs.loginServer
    registryName: containerRegistry.outputs.registryName
    cosmosConnectionString: cosmosDb.outputs.connectionString
    searchProvider: searchProvider
  }
}

module search 'modules/search.bicep' = if (searchProvider == 'AzureAISearch') {
  name: 'search'
  params: {
    searchServiceName: searchServiceName
    location: location
  }
}

output functionAppUrl string = functionApp.outputs.functionAppUrl
output mcpServerUrl string = containerApp.outputs.containerAppUrl
output cosmosAccountName string = cosmosDb.outputs.accountName
output containerRegistryLoginServer string = containerRegistry.outputs.loginServer
