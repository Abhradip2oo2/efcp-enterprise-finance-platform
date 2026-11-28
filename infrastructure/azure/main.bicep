param location string = resourceGroup().location
param environmentName string = 'efcp-prod'
@secure()
param sqlAdminPassword string
param acrName string

resource logAnalytics 'Microsoft.OperationalInsights/workspaces@2023-09-01' = {
  name: '${environmentName}-logs'
  location: location
  properties: {
    sku: { name: 'PerGB2018' }
    retentionInDays: 30
  }
}

resource containerAppEnv 'Microsoft.App/managedEnvironments@2024-03-01' = {
  name: '${environmentName}-cae'
  location: location
  properties: {
    appLogsConfiguration: {
      destination: 'log-analytics'
      logAnalyticsConfiguration: {
        customerId: logAnalytics.properties.customerId
        sharedKey: logAnalytics.listKeys().primarySharedKey
      }
    }
  }
}

resource acr 'Microsoft.ContainerRegistry/registries@2023-07-01' = {
  name: acrName
  location: location
  sku: { name: 'Basic' }
  properties: { adminUserEnabled: false }
}

resource sqlServer 'Microsoft.Sql/servers@2023-08-01-preview' = {
  name: '${environmentName}-sql'
  location: location
  properties: {
    administratorLogin: 'efcpadmin'
    administratorLoginPassword: sqlAdminPassword
    minimalTlsVersion: '1.2'
  }
}

resource identityDb 'Microsoft.Sql/servers/databases@2023-08-01-preview' = {
  parent: sqlServer
  name: 'EFCP_IdentityDb'
  location: location
  sku: { name: 'Basic', tier: 'Basic' }
}

resource financeDb 'Microsoft.Sql/servers/databases@2023-08-01-preview' = {
  parent: sqlServer
  name: 'EFCP_FinanceDb'
  location: location
  sku: { name: 'Basic', tier: 'Basic' }
}

resource storage 'Microsoft.Storage/storageAccounts@2023-05-01' = {
  name: replace('${environmentName}docs', '-', '')
  location: location
  sku: { name: 'Standard_LRS' }
  kind: 'StorageV2'
  properties: {
    allowBlobPublicAccess: false
    minimumTlsVersion: 'TLS1_2'
  }
}

resource redis 'Microsoft.Cache/redis@2024-03-01' = {
  name: '${environmentName}-redis'
  location: location
  properties: {
    sku: { name: 'Basic', family: 'C', capacity: 0 }
    enableNonSslPort: false
    minimumTlsVersion: '1.2'
  }
}
