namespace PlanningPoker.Core.Decks;

/// <summary>The kinds of deck a dealer can choose when opening a table.</summary>
public enum DeckType
{
    /// <summary>0, 1, 2, 3, 5, 8, 13, 21 and "?".</summary>
    Fibonacci,

    /// <summary>XS, S, M, L, XL and "?".</summary>
    TShirt,
}
