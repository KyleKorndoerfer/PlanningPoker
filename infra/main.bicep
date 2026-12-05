// Planning Poker Table: everything the app needs inside one resource group.
// Deploy with: az deployment group create --resource-group <rg> --parameters infra/main.bicepparam
// See docs/deploy-azure.md.

targetScope = 'resourceGroup'

@description('Name of the web app. It becomes https://<appName>.azurewebsites.net, so it must be unique across Azure.')
@minLength(2)
@maxLength(60)
param appName string

@description('Azure region. Defaults to the resource group\'s region.')
param location string = resourceGroup().location

@description('App Service plan size. Basic or higher is required for Always On; Free would unload the app and wipe open tables.')
@allowed([
  'B1'
  'B2'
  'B3'
  'S1'
  'P0v3'
  'P1v3'
])
param skuName string = 'B1'

@description('.NET version the Linux runtime should use.')
param dotnetVersion string = '11.0'

@description('Extra app settings, for example { Tables__IdleTimeout: \'00:45:00\' }. Merged over the defaults below.')
param extraAppSettings object = {}

@description('Tags applied to every resource.')
param tags object = {
  app: 'planning-poker'
}

var defaultAppSettings = {
  ASPNETCORE_ENVIRONMENT: 'Production'
}

var appSettings = union(defaultAppSettings, extraAppSettings)

resource plan 'Microsoft.Web/serverfarms@2024-04-01' = {
  name: 'asp-${appName}'
  location: location
  tags: tags
  kind: 'linux'
  sku: {
    name: skuName
    // Exactly one instance: tables live in memory, so a second instance would not see them.
    capacity: 1
  }
  properties: {
    reserved: true // required for Linux plans
  }
}

resource app 'Microsoft.Web/sites@2024-04-01' = {
  name: appName
  location: location
  tags: tags
  kind: 'app,linux'
  properties: {
    serverFarmId: plan.id
    httpsOnly: true
    // Sticky sessions keep a browser on the same instance; harmless with one instance and
    // required by Blazor Server if this is ever scaled out.
    clientAffinityEnabled: true
    siteConfig: {
      linuxFxVersion: 'DOTNETCORE|${dotnetVersion}'
      alwaysOn: true // keeps tables and the background sweeper alive between visits
      webSocketsEnabled: true // Blazor Server's live connection
      http20Enabled: true
      minTlsVersion: '1.2'
      scmMinTlsVersion: '1.2'
      ftpsState: 'Disabled'
      healthCheckPath: '/healthz'
      appSettings: [
        for setting in items(appSettings): {
          name: setting.key
          value: setting.value
        }
      ]
    }
  }
}

// Turn off username/password publishing (FTP and the deployment site). Deployments then need
// a Microsoft Entra sign-in, which `az webapp deploy` uses.
resource ftpPublishing 'Microsoft.Web/sites/basicPublishingCredentialsPolicies@2024-04-01' = {
  parent: app
  name: 'ftp'
  properties: {
    allow: false
  }
}

resource scmPublishing 'Microsoft.Web/sites/basicPublishingCredentialsPolicies@2024-04-01' = {
  parent: app
  name: 'scm'
  properties: {
    allow: false
  }
}

// Keep a few days of app and HTTP logs on the app's file system so `az webapp log tail` works.
resource logs 'Microsoft.Web/sites/config@2024-04-01' = {
  parent: app
  name: 'logs'
  properties: {
    applicationLogs: {
      fileSystem: {
        level: 'Information'
      }
    }
    httpLogs: {
      fileSystem: {
        enabled: true
        retentionInDays: 3
        retentionInMb: 35
      }
    }
    detailedErrorMessages: {
      enabled: false
    }
    failedRequestsTracing: {
      enabled: false
    }
  }
}

@description('The site\'s address.')
output appUrl string = 'https://${app.properties.defaultHostName}'

@description('The web app name, for az webapp commands.')
output appName string = app.name
