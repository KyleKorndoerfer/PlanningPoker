using PlanningPoker.Core.Decks;

namespace PlanningPoker.Core.Rooms;

/// <summary>
/// One seat as a particular viewer is allowed to see it. <see cref="Card"/> is only filled in
/// for the viewer's own seat, or for everyone once the cards are revealed. <see cref="IsAway"/>
/// means the player has no page open right now (closed the tab, lost their connection).
/// <see cref="AvatarUrl"/> is the image to show, or null to show the player's initials.
/// </summary>
public sealed record SeatView(
    int Position,
    string Name,
    string? AvatarUrl,
    bool IsYou,
    bool IsDealer,
    bool IsAway,
    bool HasPlayed,
    Card? Card);
