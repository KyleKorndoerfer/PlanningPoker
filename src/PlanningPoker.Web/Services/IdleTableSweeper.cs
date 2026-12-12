using PlanningPoker.Core.Rooms;

namespace PlanningPoker.Web.Services;

/// <summary>
/// Background job that hands the dealer role on when the dealer goes away, frees seats of players
/// who have gone away and closes tables that are no
/// longer in use, so abandoned tables do not pile up in memory. Settings live under "Tables"
/// in appsettings.json.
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
        var maxQuiet = configuration.GetValue("Tables:MaxQuietTime", TimeSpan.FromHours(3));
        var awayGrace = configuration.GetValue("Tables:AwayGracePeriod", TimeSpan.FromMinutes(2));
        var dealerHandoff = configuration.GetValue("Tables:DealerHandoffAfter", TimeSpan.FromSeconds(10));
        var every = configuration.GetValue("Tables:SweepInterval", TimeSpan.FromSeconds(5));

        using var timer = new PeriodicTimer(every, time);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                tables.PassDealerFromAwayDealers(dealerHandoff);
                int freed = tables.RemoveAwayPlayers(awayGrace);
                int closed = tables.CloseIdleTables(idleFor, maxQuiet);
                if (freed > 0 || closed > 0)
                {
                    LogSwept(freed, closed, tables.OpenTableCount);
                }
            }
            catch (Exception ex)
            {
                // An error that escapes a background service stops the whole site, which would
                // close every table. Log it and try again on the next tick.
                LogSweepFailed(ex);
            }
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Freed {Freed} seats and closed {Closed} tables; {Open} still open.")]
    private partial void LogSwept(int freed, int closed, int open);

    [LoggerMessage(Level = LogLevel.Error, Message = "A table sweep failed; trying again on the next one.")]
    private partial void LogSweepFailed(Exception ex);
}
