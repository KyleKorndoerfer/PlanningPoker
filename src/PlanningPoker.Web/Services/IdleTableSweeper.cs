using PlanningPoker.Core.Rooms;

namespace PlanningPoker.Web.Services;

/// <summary>
/// Background job that closes tables nobody has used for a while, so abandoned tables do not
/// pile up in memory. Settings live under "Tables" in appsettings.json.
/// </summary>
public sealed partial class IdleTableSweeper(
    TableService tables,
    IConfiguration configuration,
    TimeProvider time,
    ILogger<IdleTableSweeper> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var idleFor = configuration.GetValue("Tables:IdleTimeout", TimeSpan.FromMinutes(30));
        var every = configuration.GetValue("Tables:SweepInterval", TimeSpan.FromMinutes(1));

        using var timer = new PeriodicTimer(every, time);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            var closed = tables.CloseIdleTables(idleFor);
            if (closed > 0)
            {
                LogClosed(closed, tables.OpenTableCount);
            }
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Closed {Closed} idle tables; {Open} still open.")]
    private partial void LogClosed(int closed, int open);
}
