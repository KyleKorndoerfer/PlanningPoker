namespace PlanningPoker.Web.Services;

/// <summary>Avatar colours and initials for seats. Purely presentational.</summary>
public static class SeatStyle
{
    // Each colour keeps white initials above 4.5:1 contrast.
    private static readonly string[] Colors =
    [
        "#a16207", "#c2410c", "#1d4ed8", "#7c3aed", "#0f766e", "#be185d",
        "#b91c1c", "#4d7c0f", "#0369a1", "#9333ea", "#b45309", "#475569",
    ];

    public static string ColorFor(int position) => Colors[position % Colors.Length];

    // Chip colours, one per card in deck order. Dashed white edges keep them distinct.
    private static readonly string[] Chips =
    [
        "#b91c1c", "#1d4ed8", "#15803d", "#7c3aed", "#c2410c",
        "#0f766e", "#be185d", "#a16207", "#475569",
    ];

    public static string ChipColorFor(int cardIndex) => Chips[cardIndex % Chips.Length];

    public static string Initials(string name)
    {
        var words = name.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var initials = string.Concat(words.Take(2).Select(w => char.ToUpperInvariant(w[0])));
        return initials.Length > 0 ? initials : "?";
    }
}
