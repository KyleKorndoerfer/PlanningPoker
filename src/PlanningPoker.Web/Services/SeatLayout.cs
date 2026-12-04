using System.Globalization;
using PlanningPoker.Core.Rooms;

namespace PlanningPoker.Web.Services;

/// <summary>Where one seat sits on the felt, as percentages of the table area.</summary>
public sealed record PlacedSeat(SeatView Seat, string AvatarLeft, string AvatarTop, string CardLeft, string CardTop);

/// <summary>
/// Spreads however many players are seated evenly around the oval, starting with you at the
/// bottom and going clockwise in seat order, so everyone sees the table from their own chair.
/// </summary>
public static class SeatLayout
{
    // Radii as a percentage of the table area: avatars sit on the rail, cards on the felt.
    private const double AvatarRadiusX = 46, AvatarRadiusY = 45;
    private const double CardRadiusX = 30, CardRadiusY = 27;

    public static IReadOnlyList<PlacedSeat> Place(IReadOnlyList<SeatView> seats)
    {
        ArgumentNullException.ThrowIfNull(seats);
        if (seats.Count == 0)
        {
            return [];
        }

        var you = Math.Max(0, seats.ToList().FindIndex(s => s.IsYou));
        var ordered = seats.Skip(you).Concat(seats.Take(you)).ToList();
        var step = 360.0 / ordered.Count;

        return ordered
            .Select((seat, i) =>
            {
                // 90 degrees is straight down on screen; adding degrees moves clockwise.
                var radians = (90 + (i * step)) * Math.PI / 180;
                var (cos, sin) = (Math.Cos(radians), Math.Sin(radians));
                return new PlacedSeat(
                    seat,
                    Percent(50 + (AvatarRadiusX * cos)),
                    Percent(50 + (AvatarRadiusY * sin)),
                    Percent(50 + (CardRadiusX * cos)),
                    Percent(50 + (CardRadiusY * sin)));
            })
            .ToList();
    }

    private static string Percent(double value) => value.ToString("0.0", CultureInfo.InvariantCulture) + "%";
}
