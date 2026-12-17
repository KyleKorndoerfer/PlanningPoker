using System.Collections.Concurrent;
using PlanningPoker.Core.Avatars;
using PlanningPoker.Core.Decks;
using PlanningPoker.Core.Tables;

namespace PlanningPoker.Core.Rooms;

/// <summary>
/// Keeps every open table in memory, knows who is connected to each one, and tells watchers
/// when a table changes. Register it as a singleton: one instance serves every player's circuit.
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
    private readonly AvatarCatalog _avatars;

    public TableService(TimeProvider time, AvatarCatalog avatars)
    {
        ArgumentNullException.ThrowIfNull(time);
        ArgumentNullException.ThrowIfNull(avatars);

        _time = time;
        _avatars = avatars;
    }

    public int OpenTableCount => _rooms.Count;

    /// <summary>
    /// Opens a table and returns its room code. The caller becomes the dealer. Everyone at the table
    /// picks from the avatar pack <paramref name="avatarPackId"/>; the default pack is used when it is
    /// null or not in the catalog.
    /// </summary>
    public string Open(string name, DeckType deckType, Guid dealerId, string? avatarPackId = null)
    {
        var pack = _avatars.Find(avatarPackId) ?? _avatars.Default;

        if (_rooms.Count >= MaxOpenTables)
        {
            throw new TableRuleException("The casino is full right now. Try again in a little while.");
        }

        while (true)
        {
            var code = RoomCode.Generate();
            var table = Table.Open(code, name, deckType, dealerId, pack);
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
        if (!TryGetRoom(code, out Room? room))
        {
            return null;
        }

        lock (room.Gate)
        {
            return room.IsClosed ? null : TableView.For(room.Table, viewerId, room.IsConnected, _avatars, room.Version);
        }
    }

    /// <summary>Seats a player, or renames them and sets their avatar if already seated. A null avatar shows initials.</summary>
    public void Sit(string code, Guid playerId, string name, string? avatarId = null) =>
        Change(code, t => t.Sit(playerId, name, avatarId));

    /// <summary>Changes a seated player's avatar; null goes back to initials. Everyone at the table sees the change.</summary>
    public void ChangeAvatar(string code, Guid playerId, string? avatarId) =>
        Change(code, t => t.ChangeAvatar(playerId, avatarId));

    public void Leave(string code, Guid playerId) => Change(code, t => t.Leave(playerId));

    public void Play(string code, Guid playerId, string cardLabel) => Change(code, t => t.Play(playerId, cardLabel));

    public void TakeBack(string code, Guid playerId) => Change(code, t => t.TakeBack(playerId));

    public void Reveal(string code, Guid playerId) => Change(code, t => t.Reveal(playerId));

    public void DealNewRound(string code, Guid playerId) => Change(code, t => t.DealNewRound(playerId));

    /// <summary>
    /// Connects <paramref name="playerId"/>'s page to the table: <paramref name="onChanged"/> is
    /// called whenever the table changes, and the player counts as present while the connection
    /// is online. A player with several tabs open stays present until the last one goes.
    /// </summary>
    /// <remarks>
    /// Blazor components should dispose the connection in their own Dispose, and mark it offline
    /// and online again as their circuit drops and reconnects (see the web app's CircuitPresence).
    /// The callback runs on whichever thread made the change, so components must hop back with
    /// InvokeAsync. It must not throw.
    /// </remarks>
    public TableConnection Watch(string code, Guid playerId, Action onChanged)
    {
        ArgumentNullException.ThrowIfNull(onChanged);
        if (!TryGetRoom(code, out Room? room))
        {
            throw new TableRuleException("This table has closed.");
        }

        var connection = new TableConnection(this, room, playerId, onChanged);
        Action[] notify;
        lock (room.Gate)
        {
            if (room.IsClosed)
            {
                throw new TableRuleException("This table has closed.");
            }

            // The new page is not told about its own arrival: it reads a fresh view right after.
            notify = GoOnlineLocked(room, connection);
            room.Watchers.Add(connection);
        }

        Notify(notify);
        return connection;
    }

    /// <summary>
    /// Hands the dealer role on when the dealer has had no page open for longer than
    /// <paramref name="after"/>, so the table is never stuck waiting for a reveal. The role goes
    /// to the next connected player clockwise and stays there even if the old dealer comes back.
    /// Returns how many tables got a new dealer.
    /// </summary>
    public int PassDealerFromAwayDealers(TimeSpan after)
    {
        DateTimeOffset now = _time.GetUtcNow();
        var passed = 0;
        foreach (Room room in _rooms.Values)
        {
            Action[] notify;
            lock (room.Gate)
            {
                Guid dealer = room.Table.DealerId;
                if (room.IsClosed
                    || room.IsConnected(dealer)
                    || now - room.AwaySince(dealer, now) <= after
                    || !room.Table.PassDealer(room.IsConnected))
                {
                    continue;
                }

                room.Version++;
                passed++;
                notify = room.Callbacks();
            }

            Notify(notify);
        }

        return passed;
    }

    /// <summary>
    /// Frees the seats of players who have had no page open for longer than <paramref name="grace"/>.
    /// The grace period covers page refreshes and short network drops. If the dealer is freed,
    /// the next player clockwise becomes dealer. Returns how many seats were freed.
    /// </summary>
    public int RemoveAwayPlayers(TimeSpan grace)
    {
        DateTimeOffset now = _time.GetUtcNow();
        var removed = 0;
        foreach (Room room in _rooms.Values)
        {
            Action[] notify;
            lock (room.Gate)
            {
                var gone = room.Table.Seats
                    .Where(s => !room.IsConnected(s.PlayerId) && now - room.AwaySince(s.PlayerId, now) > grace)
                    .ToList();
                if (gone.Count == 0)
                {
                    continue;
                }

                foreach (Seat? seat in gone)
                {
                    room.Table.Leave(seat.PlayerId);
                    room.Forget(seat.PlayerId);
                }

                room.Version++;
                removed += gone.Count;
                notify = room.Callbacks();
            }

            Notify(notify);
        }

        return removed;
    }

    /// <summary>
    /// Closes tables that are no longer in use. A table closes when nobody has had it open for
    /// <paramref name="idleFor"/>, or when nobody has done anything at it (sat, played, revealed,
    /// dealt) for <paramref name="maxQuiet"/> even though pages are still open, which catches
    /// forgotten browser tabs. Returns how many tables closed.
    /// </summary>
    public int CloseIdleTables(TimeSpan idleFor, TimeSpan maxQuiet)
    {
        DateTimeOffset now = _time.GetUtcNow();
        var closed = 0;
        foreach (var (code, room) in _rooms)
        {
            Action[] notify;
            lock (room.Gate)
            {
                if (room.AnyoneOnline)
                {
                    room.LastPresence = now;
                }

                DateTimeOffset lastUsed = room.LastChange > room.LastPresence ? room.LastChange : room.LastPresence;
                var idle = !room.AnyoneOnline && now - lastUsed > idleFor;
                var quiet = now - room.LastChange > maxQuiet;
                if (!idle && !quiet)
                {
                    continue;
                }

                _rooms.TryRemove(code, out _);
                room.IsClosed = true;
                room.Version++;
                notify = room.Callbacks();
            }

            closed++;
            Notify(notify);
        }

        return closed;
    }

    private void Change(string code, Action<Table> change)
    {
        if (!TryGetRoom(code, out var room))
        {
            throw new TableRuleException("This table has closed.");
        }

        Action[] notify;
        lock (room.Gate)
        {
            if (room.IsClosed)
            {
                throw new TableRuleException("This table has closed.");
            }

            change(room.Table);
            room.Version++;
            room.LastChange = _time.GetUtcNow();
            notify = room.Callbacks();
        }

        Notify(notify);
    }

    internal void SetOnline(Room room, TableConnection connection, bool online)
    {
        Action[] notify;
        lock (room.Gate)
        {
            if (room.IsClosed || !room.Watchers.Contains(connection) || connection.IsOnline == online)
            {
                return;
            }

            notify = online ? GoOnlineLocked(room, connection) : GoOfflineLocked(room, connection);
        }

        Notify(notify);
    }

    internal void Close(Room room, TableConnection connection)
    {
        Action[] notify = [];
        lock (room.Gate)
        {
            if (!room.Watchers.Remove(connection))
            {
                return;
            }

            if (connection.IsOnline && !room.IsClosed)
            {
                notify = GoOfflineLocked(room, connection);
            }
        }

        Notify(notify);
    }

    private Action[] GoOnlineLocked(Room room, TableConnection connection)
    {
        connection.IsOnline = true;
        room.LastPresence = _time.GetUtcNow();
        if (room.Connect(connection.PlayerId) && room.Table.IsSeated(connection.PlayerId))
        {
            // Came back: everyone else should see the "away" tag disappear.
            room.Version++;
            return room.Callbacks();
        }

        return [];
    }

    private Action[] GoOfflineLocked(Room room, TableConnection connection)
    {
        connection.IsOnline = false;
        room.LastPresence = _time.GetUtcNow();
        if (room.Disconnect(connection.PlayerId, room.LastPresence) && room.Table.IsSeated(connection.PlayerId))
        {
            // Last page for this player went: show them as away to everyone else.
            room.Version++;
            return room.Callbacks();
        }

        return [];
    }

    private static void Notify(Action[] callbacks)
    {
        foreach (var callback in callbacks)
        {
            callback();
        }
    }

    private bool TryGetRoom(string code, out Room room)
    {
        room = null!;
        return RoomCode.Normalize(code) is { } key && _rooms.TryGetValue(key, out room!);
    }

    /// <summary>A table plus everything the service tracks about it. Guard every access with <see cref="Gate"/>.</summary>
    internal sealed class Room(Table table, DateTimeOffset openedAt)
    {
        private readonly Dictionary<Guid, int> _connections = [];
        private readonly Dictionary<Guid, DateTimeOffset> _awaySince = [];

        public Lock Gate { get; } = new();

        public Table Table { get; } = table;

        public List<TableConnection> Watchers { get; } = [];

        /// <summary>When someone last sat, played, revealed, dealt or left.</summary>
        public DateTimeOffset LastChange { get; set; } = openedAt;

        /// <summary>When someone last had the table open (connected, disconnected, or still connected at a sweep).</summary>
        public DateTimeOffset LastPresence { get; set; } = openedAt;

        public long Version { get; set; }

        public bool IsClosed { get; set; }

        public bool IsConnected(Guid playerId) => _connections.ContainsKey(playerId);

        /// <summary>When the player's last page closed. A seated player never seen connected counts from now.</summary>
        public DateTimeOffset AwaySince(Guid playerId, DateTimeOffset now)
        {
            if (!_awaySince.TryGetValue(playerId, out var since))
            {
                _awaySince[playerId] = since = now;
            }

            return since;
        }

        /// <summary>Returns true if this is the player's first open page.</summary>
        public bool Connect(Guid playerId)
        {
            _awaySince.Remove(playerId);
            _connections[playerId] = _connections.GetValueOrDefault(playerId) + 1;
            return _connections[playerId] == 1;
        }

        /// <summary>Returns true if that was the player's last open page.</summary>
        public bool Disconnect(Guid playerId, DateTimeOffset now)
        {
            var left = _connections.GetValueOrDefault(playerId) - 1;
            if (left > 0)
            {
                _connections[playerId] = left;
                return false;
            }

            _connections.Remove(playerId);
            _awaySince[playerId] = now;
            return true;
        }

        public void Forget(Guid playerId) => _awaySince.Remove(playerId);

        public Action[] Callbacks() => [.. Watchers.Select(w => w.OnChanged)];

        public bool AnyoneOnline => Watchers.Any(w => w.IsOnline);
    }
}
