using PlanningPoker.Core.Decks;

namespace PlanningPoker.Core.Tests.Decks;

public class DeckTests
{
    [Fact]
    public void Fibonacci_has_cards_zero_to_twentyone_then_unsure()
    {
        var labels = Deck.Fibonacci.Cards.Select(c => c.Label);

        Assert.Equal(["0", "1", "2", "3", "5", "8", "13", "21", "?"], labels);
    }

    [Fact]
    public void TShirt_has_sizes_xs_to_xl_then_unsure()
    {
        var labels = Deck.TShirt.Cards.Select(c => c.Label);

        Assert.Equal(["XS", "S", "M", "L", "XL", "?"], labels);
    }

    [Fact]
    public void Every_fibonacci_card_except_unsure_has_points()
    {
        Assert.All(Deck.Fibonacci.Cards.Where(c => !c.IsUnsure), c => Assert.NotNull(c.Points));
    }

    [Theory]
    [InlineData(DeckType.Fibonacci)]
    [InlineData(DeckType.TShirt)]
    public void For_returns_the_deck_of_that_type(DeckType type)
    {
        Assert.Equal(type, Deck.For(type).Type);
    }

    [Theory]
    [InlineData("m", "M")]
    [InlineData("XL", "XL")]
    public void Find_ignores_case(string input, string expected)
    {
        Assert.Equal(expected, Deck.TShirt.Find(input)?.Label);
    }

    [Fact]
    public void Find_returns_null_for_a_card_not_in_the_deck()
    {
        Assert.Null(Deck.Fibonacci.Find("40"));
    }
}
