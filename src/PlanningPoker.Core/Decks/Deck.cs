namespace PlanningPoker.Core.Decks;

/// <summary>An ordered, read-only set of cards. Order matters: it is low to high.</summary>
public sealed class Deck
{
    public const string UnsureLabel = "?";

    public static Deck Fibonacci { get; } = new(
        DeckType.Fibonacci,
        "Fibonacci",
        [
            new("0", 0m), new("1", 1m), new("2", 2m), new("3", 3m),
            new("5", 5m), new("8", 8m), new("13", 13m), new("21", 21m),
            new(UnsureLabel, null),
        ]);

    public static Deck TShirt { get; } = new(
        DeckType.TShirt,
        "T-shirt",
        [
            new("XS", null), new("S", null), new("M", null),
            new("L", null), new("XL", null),
            new(UnsureLabel, null),
        ]);

    private Deck(DeckType type, string displayName, IReadOnlyList<Card> cards)
    {
        Type = type;
        DisplayName = displayName;
        Cards = cards;
    }

    public DeckType Type { get; }

    public string DisplayName { get; }

    public IReadOnlyList<Card> Cards { get; }

    public static Deck For(DeckType type) => type switch
    {
        DeckType.Fibonacci => Fibonacci,
        DeckType.TShirt => TShirt,
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, "Unknown deck type."),
    };

    /// <summary>Finds a card by its label, or returns null if this deck has no such card.</summary>
    public Card? Find(string label) =>
        Cards.FirstOrDefault(c => string.Equals(c.Label, label, StringComparison.OrdinalIgnoreCase));
}
