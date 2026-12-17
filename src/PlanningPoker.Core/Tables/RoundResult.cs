using PlanningPoker.Core.Decks;

namespace PlanningPoker.Core.Tables;

/// <summary>
/// What the table shows after the reveal. "?" cards appear in <see cref="Counts"/> but never
/// count toward the average, the most common card, the suggestion or the agreement.
/// </summary>
public sealed class RoundResult
{
    private RoundResult(
        IReadOnlyList<CardCount> counts,
        decimal? average,
        Card? mostCommon,
        Card? suggested,
        Agreement agreement)
    {
        Counts = counts;
        Average = average;
        MostCommon = mostCommon;
        Suggested = suggested;
        Agreement = agreement;
    }

    /// <summary>One entry per card that was played, in deck order (low to high).</summary>
    public IReadOnlyList<CardCount> Counts { get; }

    /// <summary>Mean of the counted cards' points. Null for decks without points, or when nothing counts.</summary>
    public decimal? Average { get; }

    /// <summary>The counted card played most often. On a tie, the larger card wins.</summary>
    public Card? MostCommon { get; }

    /// <summary>
    /// The card the table should settle on. With points: the deck card nearest the average,
    /// rounding up on a tie. Without points: <see cref="MostCommon"/>.
    /// </summary>
    public Card? Suggested { get; }

    public Agreement Agreement { get; }

    /// <summary>
    /// True when at least two players played and every card is the same, with no "?" cards.
    /// The table celebrates this; <see cref="Agreement.Consensus"/> alone ignores "?" and allows one voter.
    /// </summary>
    public bool IsUnanimous =>
        Agreement == Agreement.Consensus && CardsPlayed >= 2 && Counts.All(c => !c.Card.IsUnsure);

    /// <summary>Total number of cards played, "?" included.</summary>
    public int CardsPlayed => Counts.Sum(c => c.Count);

    public static RoundResult Calculate(Deck deck, IEnumerable<Card> played)
    {
        ArgumentNullException.ThrowIfNull(deck);
        ArgumentNullException.ThrowIfNull(played);

        var playedList = played.ToList();
        var counts = deck.Cards
            .Select(card => new CardCount(card, playedList.Count(p => p == card)))
            .Where(c => c.Count > 0)
            .ToList();

        var counted = counts.Where(c => !c.Card.IsUnsure).ToList();
        if (counted.Count == 0)
        {
            return new RoundResult(counts, null, null, null, Agreement.NoVotes);
        }

        // Counts are in deck order, so on a tie the later (larger) card wins.
        var mostCommon = counted.Aggregate((best, next) => next.Count >= best.Count ? next : best).Card;

        decimal? average = null;
        var suggested = mostCommon;
        if (counted.All(c => c.Card.Points.HasValue))
        {
            var totalPoints = counted.Sum(c => c.Card.Points!.Value * c.Count);
            average = totalPoints / counted.Sum(c => c.Count);
            suggested = NearestCard(deck, average.Value);
        }

        return new RoundResult(counts, average, mostCommon, suggested, AgreementOf(deck, counted));
    }

    private static Card NearestCard(Deck deck, decimal value)
    {
        // Deck order is low to high, so "<=" lets the larger card win a tie.
        return deck.Cards
            .Where(c => c.Points.HasValue)
            .Aggregate((best, next) =>
                Math.Abs(next.Points!.Value - value) <= Math.Abs(best.Points!.Value - value) ? next : best);
    }

    private static Agreement AgreementOf(Deck deck, List<CardCount> counted)
    {
        var positions = counted.Select(c => IndexOf(deck, c.Card)).ToList();
        var spread = positions.Max() - positions.Min();
        return spread switch
        {
            0 => Agreement.Consensus,
            1 => Agreement.Close,
            _ => Agreement.Wide,
        };
    }

    private static int IndexOf(Deck deck, Card card)
    {
        for (var i = 0; i < deck.Cards.Count; i++)
        {
            if (deck.Cards[i] == card)
            {
                return i;
            }
        }

        throw new ArgumentException($"Card '{card.Label}' is not in the {deck.DisplayName} deck.", nameof(card));
    }
}
