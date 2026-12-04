namespace PlanningPoker.Core.Decks;

/// <summary>
/// One card in a deck. <see cref="Points"/> is the numeric value used for averages,
/// or null for cards that carry no number (T-shirt sizes and "?").
/// </summary>
public sealed record Card(string Label, decimal? Points)
{
    /// <summary>True for the "?" card, which means "not sure" and never counts toward results.</summary>
    public bool IsUnsure => Label == Deck.UnsureLabel;
}
