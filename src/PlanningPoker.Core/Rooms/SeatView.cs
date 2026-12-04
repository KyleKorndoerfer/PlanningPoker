using PlanningPoker.Core.Decks;

namespace PlanningPoker.Core.Rooms;

/// <summary>
/// One seat as a particular viewer is allowed to see it. <see cref="Card"/> is only filled in
/// for the viewer's own seat, or for everyone once the cards are revealed.
/// </summary>
public sealed record SeatView(
    int Position,
    string Name,
    bool IsYou,
    bool IsDealer,
    bool HasPlayed,
    Card? Card);
