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

@description('Days to keep telemetry. Azure allows 4 to 730 on these tables; anything up to 90 costs no more.')
@minValue(4)
@maxValue(730)
param telemetryRetentionDays int = 30

@description('Most telemetry to accept per day, in GB (a string because Bicep has no decimals). When it is reached nothing more is collected that day, exceptions included. 0.15 stays within the 5 GB a month that is free per billing account.')
param telemetryDailyCapGb string = '0.15'

@description('Where to send an email when the app logs an exception. Empty means no alert is created.')
param alertEmail string = ''

@description('Tags applied to every resource.')
param tags object = {
  app: 'planning-poker'
}

var defaultAppSettings = {
  ASPNETCORE_ENVIRONMENT: 'Production'
}

var appSettings = union(defaultAppSettings, extraAppSettings)

var appSettingList = [
  for setting in items(appSettings): {
    name: setting.key
    value: setting.value
  }
]

// The Application Insights tables the app writes to.
var telemetryTables = [
  'AppDependencies'
  'AppExceptions'
  'AppMetrics'
  'AppPerformanceCounters'
  'AppRequests'
  'AppTraces'
]

// Where telemetry is stored.
resource workspace 'Microsoft.OperationalInsights/workspaces@2025-02-01' = {
  name: take('log-${appName}', 63)
  location: location
  tags: tags
  properties: {
    sku: {
      name: 'PerGB2018'
    }
    retentionInDays: 30 // the lowest Azure allows here; the tables below set their own
    workspaceCapping: {
      dailyQuotaGb: json(telemetryDailyCapGb)
    }
  }
}

// Application Insights tables ignore the workspace's retention and keep 90 days unless told
// otherwise. Updated one at a time because they share the workspace.
@batchSize(1)
resource tables 'Microsoft.OperationalInsights/workspaces/tables@2025-02-01' = [
  for table in telemetryTables: {
    parent: workspace
    name: table
    properties: {
      retentionInDays: telemetryRetentionDays
      totalRetentionInDays: telemetryRetentionDays
    }
  }
]

// What the app sends telemetry to, and where you read it in the portal.
resource appInsights 'Microsoft.Insights/components@2020-02-02' = {
  name: 'appi-${appName}'
  location: location
  tags: tags
  kind: 'web'
  properties: {
    Application_Type: 'web'
    WorkspaceResourceId: workspace.id
  }
}

resource alertRecipients 'Microsoft.Insights/actionGroups@2023-01-01' = if (!empty(alertEmail)) {
  name: 'ag-${appName}'
  location: 'global'
  tags: tags
  properties: {
    enabled: true
    groupShortName: 'PokerAlerts'
    emailReceivers: [
      {
        name: 'owner'
        emailAddress: alertEmail
        useCommonAlertSchema: true
      }
    ]
  }
}

// Emails once when exceptions appear, then again only after a quiet spell has cleared it.
// Each check looks back over two intervals, so exceptions that arrive late are still seen.
resource exceptionAlert 'Microsoft.Insights/scheduledQueryRules@2023-12-01' = if (!empty(alertEmail)) {
  name: 'alert-exceptions-${appName}'
  location: location
  tags: tags
  kind: 'LogAlert'
  properties: {
    displayName: 'Planning Poker: exceptions logged'
    description: 'The app logged at least one exception at Error level or above in the last 30 minutes.'
    severity: 2
    enabled: true
    scopes: [
      appInsights.id
    ]
    evaluationFrequency: 'PT15M'
    windowSize: 'PT30M'
    criteria: {
      allOf: [
        {
          // Level 3 is Error. Exceptions logged as warnings are kept but do not send email.
          query: 'exceptions | where isnull(severityLevel) or severityLevel >= 3'
          timeAggregation: 'Count'
          operator: 'GreaterThan'
          threshold: 0
        }
      ]
    }
    autoMitigate: true
    skipQueryValidation: true // a brand new workspace has no data to check the query against
    actions: {
      actionGroups: [
        alertRecipients.id
      ]
    }
  }
}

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

resource app 'Microsoft.Web/sites@2024-11-01' = {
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
      appSettings: concat(appSettingList, [
        {
          // Turns telemetry on in the app (see TelemetrySetup.cs).
          name: 'APPLICATIONINSIGHTS_CONNECTION_STRING'
          value: appInsights.properties.ConnectionString
        }
      ])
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

@description('The Application Insights resource, where errors and traces show up.')
output appInsightsName string = appInsights.name
