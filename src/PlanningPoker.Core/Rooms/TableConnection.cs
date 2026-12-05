namespace PlanningPoker.Core.Rooms;

/// <summary>
/// One open page watching one table. While it is online, its player counts as present.
/// Dispose it when the page goes away for good.
/// </summary>
public sealed class TableConnection : IDisposable
{
    private readonly TableService _service;
    private readonly TableService.Room _room;
    private int _disposed;

    internal TableConnection(TableService service, TableService.Room room, Guid playerId, Action onChanged)
    {
        _service = service;
        _room = room;
        PlayerId = playerId;
        OnChanged = onChanged;
    }

    internal Guid PlayerId { get; }

    internal Action OnChanged { get; }

    /// <summary>Only read or written while holding the room's lock.</summary>
    internal bool IsOnline { get; set; }

    /// <summary>The page lost its live connection (closed laptop, dropped Wi-Fi). Shows the player as away.</summary>
    public void GoOffline() => _service.SetOnline(_room, this, online: false);

    /// <summary>The page reconnected. Clears "away".</summary>
    public void GoOnline() => _service.SetOnline(_room, this, online: true);

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) == 0)
        {
            _service.Close(_room, this);
        }
    }
}
