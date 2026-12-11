using PlanningPoker.Core.Avatars;
using PlanningPoker.Core.Decks;

namespace PlanningPoker.Core.Tables;

/// <summary>
/// One planning poker table: up to <see cref="MaxSeats"/> seats, one deck, one round at a time.
/// </summary>
/// <remarks>
/// Not thread-safe. Several players' circuits will call into the same table at once, so the
/// service that owns tables must serialize access (for example with a lock per table).
/// </remarks>
public sealed class Table
{
    /// <summary>
    /// Guards against a leaked or mistyped invite link filling the room. The UI spaces seats
    /// evenly around the table for however many players are seated, so this is a soft cap.
    /// </summary>
    public const int MaxSeats = 12;
    public const int MaxNameLength = 24;
    public const int MaxTableNameLength = 40;

    private readonly Seat?[] _seats = new Seat?[MaxSeats];
    private readonly Dictionary<Guid, Card> _played = [];

    private Table(string code, string name, Deck deck, Guid dealerId, AvatarPack? avatarPack)
    {
        Code = code;
        Name = name;
        Deck = deck;
        DealerId = dealerId;
        AvatarPack = avatarPack;
    }

    /// <summary>The short code people type to join, such as K7QM-2XR. See <see cref="Rooms.RoomCode"/>.</summary>
    public string Code { get; }

    public string Name { get; }

    public Deck Deck { get; }

    /// <summary>The avatars players at this table can pick from, or null if the table offers none (initials only).</summary>
    public AvatarPack? AvatarPack { get; }

    /// <summary>The player who controls the reveal and the next deal. Passes on if they leave.</summary>
    public Guid DealerId { get; private set; }

    public bool IsRevealed { get; private set; }

    /// <summary>Set when the dealer reveals; cleared when a new round is dealt.</summary>
    public RoundResult? Result { get; private set; }

    /// <summary>Occupied seats, in seat order.</summary>
    public IReadOnlyList<Seat> Seats => _seats.OfType<Seat>().ToList();

    public bool IsFull => _seats.All(s => s is not null);

    /// <summary>Opens a new table. The dealer is not seated yet; they still need to enter a name and sit.</summary>
    public static Table Open(string code, string name, DeckType deckType, Guid dealerId, AvatarPack? avatarPack = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(code);

        var cleanName = name?.Trim() ?? string.Empty;
        if (cleanName.Length == 0)
        {
            throw new TableRuleException("Give the table a name.");
        }

        if (cleanName.Length > MaxTableNameLength)
        {
            throw new TableRuleException($"Table names can be at most {MaxTableNameLength} characters.");
        }

        return new Table(code.Trim().ToUpperInvariant(), cleanName, Deck.For(deckType), dealerId, avatarPack);
    }

    public bool IsDealer(Guid playerId) => playerId == DealerId;

    public bool IsSeated(Guid playerId) => FindSeat(playerId) is not null;

    public bool HasPlayed(Guid playerId) => _played.ContainsKey(playerId);

    /// <summary>
    /// The card a player has played this round. Before the reveal, only show this to the player
    /// themself: everyone else should see a face-down card.
    /// </summary>
    public Card? PlayedCard(Guid playerId) => _played.GetValueOrDefault(playerId);

    public int PlayedCount => _played.Count;

    /// <summary>
    /// Seats a player in the lowest free seat, or renames them (and sets their avatar) if they are
    /// already seated. <paramref name="avatarId"/> must be in the table's pack; null shows initials.
    /// </summary>
    public Seat Sit(Guid playerId, string name, string? avatarId = null)
    {
        var cleanName = CleanName(name);
        RequireAvatar(avatarId);

        Seat? existing = FindSeat(playerId);
        if (existing is not null)
        {
            Seat renamed = existing with { Name = cleanName, AvatarId = avatarId };
            _seats[existing.Position] = renamed;
            return renamed;
        }

        var free = Array.IndexOf(_seats, null);
        if (free < 0)
        {
            throw new TableRuleException($"All {MaxSeats} seats at this table are taken.");
        }

        var seat = new Seat(free, playerId, cleanName, avatarId);
        _seats[free] = seat;

        return seat;
    }

    /// <summary>
    /// Changes a seated player's avatar. <paramref name="avatarId"/> must be in the table's pack;
    /// null goes back to initials.
    /// </summary>
    public Seat ChangeAvatar(Guid playerId, string? avatarId)
    {
        Seat seat = FindSeat(playerId) ?? throw new TableRuleException("Take a seat before choosing an avatar.");
        RequireAvatar(avatarId);

        Seat changed = seat with { AvatarId = avatarId };
        _seats[seat.Position] = changed;

        return changed;
    }

    /// <summary>
    /// Removes a player and any card they played. If the dealer leaves, the next seated player
    /// clockwise becomes the dealer.
    /// </summary>
    public void Leave(Guid playerId)
    {
        Seat? seat = FindSeat(playerId);
        if (seat is null)
        {
            return;
        }

        _seats[seat.Position] = null;
        _played.Remove(playerId);

        if (IsDealer(playerId) && NextSeatClockwise(seat.Position, _ => true) is { } next)
        {
            DealerId = next.PlayerId;
        }
    }

    /// <summary>
    /// Hands the dealer role to the next seated player clockwise from the dealer's seat (or from
    /// the top of the table if the dealer is not seated) for whom <paramref name="canDeal"/> is true.
    /// Returns false, and changes nothing, if nobody qualifies.
    /// </summary>
    public bool PassDealer(Func<Guid, bool> canDeal)
    {
        ArgumentNullException.ThrowIfNull(canDeal);

        var from = FindSeat(DealerId)?.Position ?? MaxSeats - 1;
        Seat? next = NextSeatClockwise(from, s => s.PlayerId != DealerId && canDeal(s.PlayerId));
        if (next is null)
        {
            return false;
        }

        DealerId = next.PlayerId;
        return true;
    }

    /// <summary>Plays a card face down, replacing any card the player already played this round.</summary>
    public void Play(Guid playerId, string cardLabel)
    {
        RequireSeated(playerId);
        if (IsRevealed)
        {
            throw new TableRuleException("Cards are already face up. Wait for the dealer to deal a new round.");
        }

        Card card = Deck.Find(cardLabel)
            ?? throw new TableRuleException($"'{cardLabel}' is not a card in the {Deck.DisplayName} deck.");
        _played[playerId] = card;
    }

    /// <summary>Takes back a face-down card. Does nothing if the player has not played.</summary>
    public void TakeBack(Guid playerId)
    {
        RequireSeated(playerId);
        if (IsRevealed)
        {
            throw new TableRuleException("Cards are already face up and can't be taken back.");
        }

        _played.Remove(playerId);
    }

    /// <summary>Turns every played card face up and works out the result. Dealer only.</summary>
    public RoundResult Reveal(Guid playerId)
    {
        RequireDealer(playerId, "reveal the cards");
        if (IsRevealed)
        {
            return Result!;
        }

        if (_played.Count == 0)
        {
            throw new TableRuleException("Nobody has played a card yet.");
        }

        IsRevealed = true;
        Result = RoundResult.Calculate(Deck, _played.Values);
        return Result;
    }

    /// <summary>Clears every card and starts the next round face down. Dealer only.</summary>
    public void DealNewRound(Guid playerId)
    {
        RequireDealer(playerId, "deal a new round");

        _played.Clear();
        IsRevealed = false;
        Result = null;
    }

    private Seat? NextSeatClockwise(int fromPosition, Func<Seat, bool> eligible) =>
        Enumerable.Range(1, MaxSeats)
            .Select(offset => _seats[(fromPosition + offset) % MaxSeats])
            .FirstOrDefault(s => s is not null && eligible(s));

    private Seat? FindSeat(Guid playerId) => _seats.FirstOrDefault(s => s?.PlayerId == playerId);

    private void RequireSeated(Guid playerId)
    {
        if (!IsSeated(playerId))
        {
            throw new TableRuleException("Take a seat before playing a card.");
        }
    }

    private void RequireDealer(Guid playerId, string action)
    {
        if (!IsDealer(playerId))
        {
            throw new TableRuleException($"Only the dealer can {action}.");
        }
    }

    private void RequireAvatar(string? avatarId)
    {
        if (avatarId is not null && AvatarPack?.Contains(avatarId) != true)
        {
            throw new TableRuleException("That avatar isn't available at this table. Pick another one, or use your initials.");
        }
    }

    private static string CleanName(string name)
    {
        var clean = name?.Trim() ?? string.Empty;
        if (clean.Length == 0)
        {
            throw new TableRuleException("Enter a name to show on your seat.");
        }

        if (clean.Length > MaxNameLength)
        {
            throw new TableRuleException($"Names can be at most {MaxNameLength} characters.");
        }

        return clean;
    }
}
