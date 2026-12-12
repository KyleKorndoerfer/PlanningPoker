using Microsoft.OpenTelemetry;
using OpenTelemetry.Instrumentation.AspNetCore;

namespace PlanningPoker.Web.Services;

/// <summary>Sends errors, logs and traces to Application Insights through OpenTelemetry.</summary>
public static class TelemetrySetup
{
    /// <summary>The setting Azure uses for the connection string; infra/main.bicep fills it in.</summary>
    public const string ConnectionStringKey = "APPLICATIONINSIGHTS_CONNECTION_STRING";

    /// <summary>
    /// Turns telemetry on when a connection string is configured. Without one, as on a
    /// developer's machine, nothing is collected or sent.
    /// </summary>
    public static WebApplicationBuilder AddTelemetry(this WebApplicationBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        string? connectionString = builder.Configuration[ConnectionStringKey];
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            return builder;
        }

        builder.UseMicrosoftOpenTelemetry(options =>
        {
            options.Exporters = ExportTarget.AzureMonitor;
            options.AzureMonitor.ConnectionString = connectionString;

            // 1.0 keeps every trace. Microsoft.OpenTelemetry 1.2.0 ignores lower values
            // (https://github.com/microsoft/opentelemetry-distro-dotnet/issues/187), so leave
            // sampling off until a stable release fixes that. TracesPerSecond has to be null
            // or it overrides the ratio.
            options.AzureMonitor.TracesPerSecond = null;
            options.AzureMonitor.SamplingRatio = builder.Configuration.GetValue("Telemetry:SamplingRatio", 1.0f);

            // Keep every log and exception, whatever happens to its trace. The default (true) also
            // drops all request exceptions on .NET 11 with this version, even with sampling off.
            options.AzureMonitor.EnableTraceBasedLogsSampler = false;
        });

        // App Service calls the health check all day long; those requests tell us nothing.
        builder.Services.Configure<AspNetCoreTraceInstrumentationOptions>(options =>
            options.Filter = context => !context.Request.Path.StartsWithSegments("/healthz"));

        return builder;
    }
}
