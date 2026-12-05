using Microsoft.AspNetCore.Components.Server.Circuits;
using PlanningPoker.Core.Rooms;

namespace PlanningPoker.Web.Services;

/// <summary>
/// Watches this browser tab's live connection (its Blazor circuit) and marks the tab's table
/// connections offline the moment it drops, and online again when it reconnects. Without this,
/// a closed tab would look present until Blazor gives up on the circuit, minutes later.
/// </summary>
/// <remarks>Scoped, so there is one per circuit. Registered as a <see cref="CircuitHandler"/> in Program.cs.</remarks>
public sealed class CircuitPresence : CircuitHandler
{
    private readonly Lock _gate = new();
    private readonly HashSet<TableConnection> _connections = [];

    public void Track(TableConnection connection)
    {
        lock (_gate)
        {
            _connections.Add(connection);
        }
    }

    public void Untrack(TableConnection connection)
    {
        lock (_gate)
        {
            _connections.Remove(connection);
        }
    }

    public override Task OnConnectionDownAsync(Circuit circuit, CancellationToken cancellationToken)
    {
        foreach (var connection in Snapshot())
        {
            connection.GoOffline();
        }

        return Task.CompletedTask;
    }

    public override Task OnConnectionUpAsync(Circuit circuit, CancellationToken cancellationToken)
    {
        foreach (var connection in Snapshot())
        {
            connection.GoOnline();
        }

        return Task.CompletedTask;
    }

    private TableConnection[] Snapshot()
    {
        lock (_gate)
        {
            return [.. _connections];
        }
    }
}
