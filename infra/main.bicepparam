using './main.bicep'

// Change this before the first deployment: it must be unique across Azure.
param appName = 'planningpoker-changeme'

// Everything below is optional; the defaults are shown.
param skuName = 'B1'
param dotnetVersion = '11.0'
param extraAppSettings = {}
