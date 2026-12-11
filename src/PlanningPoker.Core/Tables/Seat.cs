namespace PlanningPoker.Core.Tables;

/// <summary>
/// A player sitting at the table. <see cref="Position"/> runs from 0 to <see cref="Table.MaxSeats"/> - 1,
/// clockwise from the bottom. <see cref="AvatarId"/> is an avatar in the table's pack, or null to show initials.
/// </summary>
public sealed record Seat(int Position, Guid PlayerId, string Name, string? AvatarId = null);
