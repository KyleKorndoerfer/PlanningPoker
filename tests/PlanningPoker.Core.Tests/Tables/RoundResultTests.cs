using PlanningPoker.Core.Decks;
using PlanningPoker.Core.Tables;

namespace PlanningPoker.Core.Tests.Tables;

public class RoundResultTests
{
    private static RoundResult Fib(params string[] labels) =>
        RoundResult.Calculate(Deck.Fibonacci, labels.Select(l => Deck.Fibonacci.Find(l)!));

    private static RoundResult Shirt(params string[] labels) =>
        RoundResult.Calculate(Deck.TShirt, labels.Select(l => Deck.TShirt.Find(l)!));

    [Fact]
    public void Fibonacci_average_ignores_unsure_cards()
    {
        var result = Fib("3", "5", "8", "?");

        Assert.Equal(16m / 3, result.Average);
        Assert.Equal(4, result.CardsPlayed);
    }

    [Fact]
    public void Fibonacci_suggests_the_nearest_card_to_the_average()
    {
        var result = Fib("5", "5", "8", "13");

        // Average 7.75, nearest card is 8.
        Assert.Equal("8", result.Suggested?.Label);
    }

    [Fact]
    public void Fibonacci_rounds_up_when_the_average_is_halfway()
    {
        var result = Fib("3", "5");

        // Average 4 is exactly between 3 and 5.
        Assert.Equal("5", result.Suggested?.Label);
    }

    [Fact]
    public void TShirt_has_no_average_and_suggests_the_most_common_size()
    {
        var result = Shirt("M", "L", "L", "S");

        Assert.Null(result.Average);
        Assert.Equal("L", result.MostCommon?.Label);
        Assert.Equal("L", result.Suggested?.Label);
    }

    [Fact]
    public void TShirt_tie_goes_to_the_larger_size()
    {
        var result = Shirt("S", "M", "M", "S");

        Assert.Equal("M", result.Suggested?.Label);
    }

    [Fact]
    public void Counts_are_in_deck_order_with_one_entry_per_card_played()
    {
        var result = Fib("8", "3", "8", "?");

        Assert.Equal(
            [("3", 1), ("8", 2), ("?", 1)],
            result.Counts.Select(c => (c.Card.Label, c.Count)));
    }

    [Fact]
    public void Only_unsure_cards_means_no_votes()
    {
        var result = Fib("?", "?");

        Assert.Equal(Agreement.NoVotes, result.Agreement);
        Assert.Null(result.Average);
        Assert.Null(result.Suggested);
        Assert.Equal(2, result.CardsPlayed);
    }

    [Theory]
    [InlineData(Agreement.Consensus, "5", "5", "5")]
    [InlineData(Agreement.Close, "5", "8", "?")]
    [InlineData(Agreement.Wide, "3", "8")]
    public void Agreement_is_measured_in_deck_steps(Agreement expected, params string[] labels)
    {
        Assert.Equal(expected, Fib(labels).Agreement);
    }

    [Fact]
    public void Matching_cards_from_everyone_are_unanimous()
    {
        var result = Fib("5", "5", "5");

        Assert.True(result.IsUnanimous);
    }

    [Fact]
    public void Matching_TShirt_sizes_are_unanimous()
    {
        var result = Shirt("M", "M");

        Assert.True(result.IsUnanimous);
    }

    [Fact]
    public void An_unsure_card_stops_unanimity_but_not_consensus()
    {
        var result = Fib("5", "5", "?");

        Assert.Equal(Agreement.Consensus, result.Agreement);
        Assert.False(result.IsUnanimous);
    }

    [Fact]
    public void A_single_card_is_not_unanimous()
    {
        var result = Fib("8");

        Assert.Equal(Agreement.Consensus, result.Agreement);
        Assert.False(result.IsUnanimous);
    }

    [Theory]
    [InlineData("5", "8")]
    [InlineData("3", "13")]
    [InlineData("?", "?")]
    public void Different_or_only_unsure_cards_are_not_unanimous(params string[] labels)
    {
        Assert.False(Fib(labels).IsUnanimous);
    }
}
