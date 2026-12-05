using PlanningPoker.Core.Decks;
using PlanningPoker.Core.Tables;

namespace PlanningPoker.Core.Rooms;

/// <summary>
/// A read-only snapshot of a table for one viewer. This is the only shape the UI renders, so
/// face-down cards and player ids can never leak to another player's browser by accident.
/// </summary>
public sealed record TableView(
    string Code,
    string Name,
    Deck Deck,
    IReadOnlyList<SeatView> Seats,
    bool IsRevealed,
    RoundResult? Result,
    bool YouAreSeated,
    bool YouAreDealer,
    Card? YourCard,
    long Version)
{
    public int PlayedCount => Seats.Count(s => s.HasPlayed);

    internal static TableView For(Table table, Guid viewerId, Func<Guid, bool> isConnected, long version)
    {
        var seats = table.Seats
            .Select(seat =>
            {
                var isYou = seat.PlayerId == viewerId;
                var card = table.PlayedCard(seat.PlayerId);
                return new SeatView(
                    seat.Position,
                    seat.Name,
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
            seats,
            table.IsRevealed,
            table.Result,
            YouAreSeated: table.IsSeated(viewerId),
            YouAreDealer: table.IsDealer(viewerId),
            YourCard: table.PlayedCard(viewerId),
            version);
    }
}
