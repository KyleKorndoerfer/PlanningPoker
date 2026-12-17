# Deploying to Azure App Service

The Azure resources are described in Bicep under [`infra/`](../infra). You create the
resource group, deploy the Bicep into it, then push the app's code. Every command here is
meant to be run by you from the repository root; nothing runs automatically, and nothing in
the repo holds Azure credentials.

## What the Bicep creates

[`infra/main.bicep`](../infra/main.bicep) creates, inside your resource group:

| Resource | Settings |
| --- | --- |
| App Service plan `asp-<appName>` | Linux, Basic B1, exactly one instance |
| Web app `<appName>` | .NET 11, HTTPS only, TLS 1.2+, FTP off, WebSockets on, Always On, HTTP/2, health check on `/healthz`, ARR affinity on |
| Publishing policies | Username/password publishing (FTP and the deployment site) turned off; deploys use your Microsoft Entra sign-in |
| Logging | App and HTTP logs kept on the app's file system for 3 days, so log tailing works |
| Log Analytics workspace `log-<appName>` | Stores the telemetry: kept 30 days, at most 0.15 GB a day |
| Application Insights `appi-<appName>` | Where you read errors and traces; the app gets its connection string as an app setting |
| Exception alert and action group | Only if you supply an email address (see step 2) |

There is no database or storage account: tables live in the app's memory.

**Why Basic (B1) and not Free (F1):** the Free tier has no Always On, so the app would be
unloaded after a quiet spell, wiping every open table and stopping the background sweeper.
Check current prices for your region on the
[Azure pricing calculator](https://azure.microsoft.com/pricing/calculator/).

## Before you start

1. Install the Azure CLI (it includes Bicep) and sign in:

   ```shell
   az login
   az account set --subscription "<subscription name or id>"   # if you have more than one
   ```

   Unless marked **Bash** or **PowerShell**, terminal commands below work in either shell.

2. Edit [`infra/main.bicepparam`](../infra/main.bicepparam) and set `appName`. It must be
   unique across Azure because it becomes `https://<appName>.azurewebsites.net`.

3. Set shell variables used below:

    **Bash:**

   ```bash
   RG='rg-planningpoker'
   LOCATION='eastus2'
   APP='replace-with-your-app-name'
   ```

   **PowerShell:**

   ```powershell
   $RG = 'rg-planningpoker'
   $LOCATION = 'eastus2'
   $APP = 'replace-with-your-app-name'
   ```

4. Confirm your region offers .NET 11 on Linux:

   **Bash:**

   ```bash
   az webapp list-runtimes --os linux --output tsv | grep -i dotnet
   ```

   **PowerShell:**

   ```powershell
   az webapp list-runtimes --os linux --output tsv | Select-String -Pattern 'dotnet'
   ```

## 1. Create the resource group

```shell
az group create --name $RG --location $LOCATION
```

## 2. Preview, then deploy the infrastructure

To get an email when the app logs an exception, set the address first. It is read from your shell
so it stays out of the repo. Leave it unset for no alert.

***Bash:**

```bash
export ALERT_EMAIL=<your address>
```

**PowerShell:**

```powershell
$env:ALERT_EMAIL = 'you@example.com'
```

`what-if` shows what would be created or changed without changing anything:

```shell
az deployment group what-if --resource-group $RG --parameters infra/main.bicepparam
```

When it looks right:

```shell
az deployment group create --resource-group $RG --parameters infra/main.bicepparam
```

The output includes `appUrl`. Re-running the same command later is safe: Bicep only changes
what differs from the template.

With an alert address set, Azure emails it to say it was added to an action group. The alert rule
has a small monthly charge; the
[Azure Monitor pricing page](https://azure.microsoft.com/pricing/details/monitor/) has the rate.

## 3. Build and deploy the app

Build and publish the app (the same in either shell):

```shell
dotnet test
dotnet publish src/PlanningPoker.Web -c Release -o ./publish
```

Create the deployment archive:

**Bash:**

```bash
(cd publish && zip -r ../app.zip .)
```

**PowerShell:**

```powershell
Compress-Archive -Path .\publish\* -DestinationPath .\app.zip -Force
```

Deploy the archive (the same in either shell):

```shell
az webapp deploy --resource-group $RG --name $APP --src-path app.zip --type zip
```

`publish/` and `app.zip` are git-ignored build output; delete them when you are done.

## 4. Check it

**Bash:**

```bash
curl "https://$APP.azurewebsites.net/healthz"    # prints Healthy
```

**PowerShell:**

```powershell
Invoke-RestMethod -Uri "https://${APP}.azurewebsites.net/healthz"    # prints Healthy
```

Then open the site, open a table, and join it from a second browser (or a private window)
using the invite link.

Within a few minutes the visit shows up in Application Insights (next section).

## Errors and traces

In the portal, open `appi-<appName>`. **Failures** groups exceptions and failed requests, and
**Logs** takes queries. Exceptions from the last day, newest first:

```kusto
exceptions
| where timestamp > ago(1d)
| project timestamp, severityLevel, type, outerMessage, operation_Name, details
| order by timestamp desc
```

- **What is sent:** unhandled errors from requests and from Blazor, errors the app logs itself,
  warnings, the app's own information messages, and a trace of each request and page event.
  Health checks are left out. Blazor can record one error more than once.
- **What is not sent:** errors while the app is starting, such as a missing avatar manifest. See
  those with `az webapp log tail`.
- **Room codes are visible:** page addresses are recorded, so anyone who can read the telemetry can
  see them. They stop working when the table closes.
- **The alert** checks every 15 minutes and emails once when exceptions at Error level appear. It
  emails again only after things have been quiet long enough for it to clear.
- **Retention and the daily cap** are `telemetryRetentionDays` and `telemetryDailyCapGb` in
  `infra/main.bicepparam`. When the cap is reached, nothing more is collected that day, exceptions
  included, so it is there for runaways and not for everyday cost control.
- **Sampling is off**: every trace is kept. `Microsoft.OpenTelemetry` 1.2.0
  [ignores the sampling settings](https://github.com/microsoft/opentelemetry-distro-dotnet/issues/187).
  Once a stable release fixes that, turn it on by adding `Telemetry__SamplingRatio: '0.2'` (keep
  20%) to `extraAppSettings`. Exceptions and logs are kept either way.

## Day-to-day commands

The commands below are the same in Bash and PowerShell:

```shell
# Live logs (Ctrl+C to stop)
az webapp log tail --resource-group $RG --name $APP

# Restart (closes every open table)
az webapp restart --resource-group $RG --name $APP

# See the current app settings
az webapp config appsettings list --resource-group $RG --name $APP --output table

# Try a different table timing without redeploying, for example a 45-minute idle timeout
az webapp config appsettings set --resource-group $RG --name $APP --settings Tables__IdleTimeout=00:45:00

# Remove that override again
az webapp config appsettings delete --resource-group $RG --name $APP --setting-names Tables__IdleTimeout
```

Settings use a double underscore for each level of `appsettings.json` (`Tables:IdleTimeout`
becomes `Tables__IdleTimeout`). Changing a setting restarts the app, which closes open tables.

**Make lasting changes in Bicep.** Deploying the Bicep again replaces the app settings with the
ones in the template, so a setting added only with `az webapp config appsettings set` is removed
on the next infrastructure deploy. To keep one, add it to `extraAppSettings` in
`infra/main.bicepparam`:

```bicep
param extraAppSettings = {
  Tables__IdleTimeout: '00:45:00'
}
```

The same goes for the plan size: change `skuName` in `infra/main.bicepparam` and redeploy,
rather than resizing in the portal.

## Things to know

- **Keep it at one instance.** Tables live in memory, so a second instance would not see the
  first one's tables. Do not enable autoscale or raise the instance count. Scaling out needs
  shared state and Azure SignalR Service, which is a separate piece of work.
- **Every deploy, restart or settings change closes all tables.** Do those between sessions.
- **Blazor's keys are handled for you.** ASP.NET Core stores its Data Protection keys (which
  protect Blazor's circuit state) under `/home` on App Service, so they survive restarts.
- **Host filtering** is left to App Service, which only routes requests for host names bound
  to the app. If you add a custom domain later, bind it in Bicep too.

## Remove everything

This deletes the resource group and everything in it, and cannot be undone:

```shell
az group delete --name $RG
```
