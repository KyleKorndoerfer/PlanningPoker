using System.Collections.Concurrent;
using PlanningPoker.Core.Decks;
using PlanningPoker.Core.Tables;

namespace PlanningPoker.Core.Rooms;

/// <summary>
/// Keeps every open table in memory and tells watchers when a table changes.
/// Register it as a singleton: one instance serves every player's circuit.
/// </summary>
/// <remarks>
/// Each table has its own lock, so players at different tables never wait on each other.
/// Watchers are called after the lock is released, so a slow watcher cannot hold up the table.
/// Tables live only as long as the process: an app restart closes them all.
/// </remarks>
public sealed class TableService
{
    /// <summary>Upper limit on open tables, so a flood of "Open table" clicks cannot exhaust memory.</summary>
    public const int MaxOpenTables = 1_000;

    private readonly ConcurrentDictionary<string, Room> _rooms = new(StringComparer.Ordinal);
    private readonly TimeProvider _time;

    public TableService(TimeProvider time)
    {
        ArgumentNullException.ThrowIfNull(time);
        _time = time;
    }

    public int OpenTableCount => _rooms.Count;

    /// <summary>Opens a table and returns its room code. The caller becomes the dealer.</summary>
    public string Open(string name, DeckType deckType, Guid dealerId)
    {
        if (_rooms.Count >= MaxOpenTables)
        {
            throw new TableRuleException("The casino is full right now. Try again in a little while.");
        }

        while (true)
        {
            var code = RoomCode.Generate();
            var table = Table.Open(code, name, deckType, dealerId);
            if (_rooms.TryAdd(code, new Room(table, _time.GetUtcNow())))
            {
                return code;
            }

            // A clash among ~17 billion codes is vanishingly rare; just roll again.
        }
    }

    public bool Exists(string code) => RoomCode.Normalize(code) is { } key && _rooms.ContainsKey(key);

    /// <summary>The table as <paramref name="viewerId"/> may see it, or null if there is no such table.</summary>
    public TableView? View(string code, Guid viewerId)
    {
        if (!TryGetRoom(code, out var room))
        {
            return null;
        }

        lock (room.Gate)
        {
            return TableView.For(room.Table, viewerId, room.Version);
        }
    }

    public void Sit(string code, Guid playerId, string name) => Change(code, t => t.Sit(playerId, name));

    public void Leave(string code, Guid playerId) => Change(code, t => t.Leave(playerId));

    public void Play(string code, Guid playerId, string cardLabel) => Change(code, t => t.Play(playerId, cardLabel));

    public void TakeBack(string code, Guid playerId) => Change(code, t => t.TakeBack(playerId));

    public void Reveal(string code, Guid playerId) => Change(code, t => t.Reveal(playerId));

    public void DealNewRound(string code, Guid playerId) => Change(code, t => t.DealNewRound(playerId));

    /// <summary>
    /// Calls <paramref name="onChanged"/> whenever the table changes, until the returned handle is
    /// disposed. Blazor components should dispose it in their own Dispose. The callback runs on
    /// whichever thread made the change, so components must hop back with InvokeAsync.
    /// It must not throw.
    /// </summary>
    public IDisposable Watch(string code, Action onChanged)
    {
        ArgumentNullException.ThrowIfNull(onChanged);
        if (!TryGetRoom(code, out var room))
        {
            throw new TableRuleException("This table has closed.");
        }

        lock (room.Gate)
        {
            room.Watchers.Add(onChanged);
        }

        return new Unwatch(room, onChanged);
    }

    /// <summary>Closes tables nobody has touched for <paramref name="idleFor"/>. Returns how many closed.</summary>
    public int CloseIdleTables(TimeSpan idleFor)
    {
        var cutoff = _time.GetUtcNow() - idleFor;
        var closed = 0;
        foreach (var (code, room) in _rooms)
        {
            Action[] watchers;
            lock (room.Gate)
            {
                if (room.LastActivity > cutoff)
                {
                    continue;
                }

                _rooms.TryRemove(code, out _);
                room.IsClosed = true;
                room.Version++;
                watchers = [.. room.Watchers];
            }

            closed++;
            Notify(watchers);
        }

        return closed;
    }

    private void Change(string code, Action<Table> change)
    {
        if (!TryGetRoom(code, out var room))
        {
            throw new TableRuleException("This table has closed.");
        }

        Action[] watchers;
        lock (room.Gate)
        {
            if (room.IsClosed)
            {
                throw new TableRuleException("This table has closed.");
            }

            change(room.Table);
            room.Version++;
            room.LastActivity = _time.GetUtcNow();
            watchers = [.. room.Watchers];
        }

        Notify(watchers);
    }

    private static void Notify(Action[] watchers)
    {
        foreach (var watcher in watchers)
        {
            watcher();
        }
    }

    private bool TryGetRoom(string code, out Room room)
    {
        room = null!;
        return RoomCode.Normalize(code) is { } key && _rooms.TryGetValue(key, out room!);
    }

    private sealed class Room(Table table, DateTimeOffset openedAt)
    {
        public Lock Gate { get; } = new();

        public Table Table { get; } = table;

        public List<Action> Watchers { get; } = [];

        public DateTimeOffset LastActivity { get; set; } = openedAt;

        public long Version { get; set; }

        public bool IsClosed { get; set; }
    }

    private sealed class Unwatch(Room room, Action onChanged) : IDisposable
    {
        private int _disposed;

        public void Dispose()
        {
            if (Interlocked.Exchange(ref _disposed, 1) == 1)
            {
                return;
            }

            lock (room.Gate)
            {
                room.Watchers.Remove(onChanged);
            }
        }
    }
}
