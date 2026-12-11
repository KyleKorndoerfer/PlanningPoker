using PlanningPoker.Core.Avatars;
using PlanningPoker.Core.Decks;
using PlanningPoker.Core.Tables;

namespace PlanningPoker.Core.Rooms;

/// <summary>
/// A read-only snapshot of a table for one viewer. This is the only shape the UI renders, so
/// face-down cards and player ids can never leak to another player's browser by accident.
/// <see cref="AvatarPack"/> is the pack players pick from here (null if none);
/// <see cref="YourAvatarId"/> is the viewer's current pick, to preselect it in the picker.
/// </summary>
public sealed record TableView(
    string Code,
    string Name,
    Deck Deck,
    AvatarPack? AvatarPack,
    IReadOnlyList<SeatView> Seats,
    bool IsRevealed,
    RoundResult? Result,
    bool YouAreSeated,
    bool YouAreDealer,
    Card? YourCard,
    string? YourAvatarId,
    long Version)
{
    public int PlayedCount => Seats.Count(s => s.HasPlayed);

    internal static TableView For(Table table, Guid viewerId, Func<Guid, bool> isConnected, AvatarCatalog avatars, long version)
    {
        var seats = table.Seats
            .Select(seat =>
            {
                var isYou = seat.PlayerId == viewerId;
                Card? card = table.PlayedCard(seat.PlayerId);

                return new SeatView(
                    seat.Position,
                    seat.Name,
                    table.AvatarPack is { } pack ? avatars.UrlFor(pack.Id, seat.AvatarId) : null,
                    isYou,
                    table.IsDealer(seat.PlayerId),
                    IsAway: !isYou && !isConnected(seat.PlayerId),
                    HasPlayed: card is not null,
                    Card: table.IsRevealed || isYou ? card : null);
            })
            .ToList();

        return new TableView(
            table.Code,
            table.Name,
            table.Deck,
            table.AvatarPack,
            seats,
            table.IsRevealed,
            table.Result,
            YouAreSeated: table.IsSeated(viewerId),
            YouAreDealer: table.IsDealer(viewerId),
            YourCard: table.PlayedCard(viewerId),
            YourAvatarId: table.Seats.FirstOrDefault(s => s.PlayerId == viewerId)?.AvatarId,
            version);
    }
}
