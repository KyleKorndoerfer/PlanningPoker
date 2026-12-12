using './main.bicep'

// Change this before the first deployment: it must be unique across Azure.
param appName = 'planningpoker-changeme'

// Everything below is optional; the defaults are shown.
param skuName = 'B1'
param dotnetVersion = '11.0'
param extraAppSettings = {}
param telemetryRetentionDays = 30
param telemetryDailyCapGb = '0.15'

// Set ALERT_EMAIL in your shell before deploying to get exception alerts; it stays out of the repo.
param alertEmail = readEnvironmentVariable('ALERT_EMAIL', '')
