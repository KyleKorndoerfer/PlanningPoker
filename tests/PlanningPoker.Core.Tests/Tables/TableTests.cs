using PlanningPoker.Core.Decks;
using PlanningPoker.Core.Tables;

namespace PlanningPoker.Core.Tests.Tables;

public class TableTests
{
    private static readonly Guid Dealer = Guid.NewGuid();
    private static readonly Guid Maya = Guid.NewGuid();

    private static Table OpenTable(DeckType deck = DeckType.Fibonacci)
    {
        var table = Table.Open("felt-7q2", "  Sprint refinement ", deck, Dealer);
        table.Sit(Dealer, "Kyle");
        table.Sit(Maya, "Maya");
        return table;
    }

    [Fact]
    public void Open_tidies_the_code_and_name()
    {
        var table = Table.Open(" felt-7q2 ", "  Sprint refinement ", DeckType.TShirt, Dealer);

        Assert.Equal("FELT-7Q2", table.Code);
        Assert.Equal("Sprint refinement", table.Name);
        Assert.Same(Deck.TShirt, table.Deck);
        Assert.True(table.IsDealer(Dealer));
        Assert.Empty(table.Seats);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("A table name that goes on and on and on and on")]
    public void Open_refuses_blank_or_long_table_names(string name)
    {
        Assert.Throws<TableRuleException>(() => Table.Open("FELT-7Q2", name, DeckType.Fibonacci, Dealer));
    }

    [Fact]
    public void Sit_takes_the_lowest_free_seat()
    {
        var table = OpenTable();
        table.Leave(Dealer);

        var seat = table.Sit(Guid.NewGuid(), "Dev");

        Assert.Equal(0, seat.Position);
    }

    [Fact]
    public void Sit_again_renames_without_taking_a_second_seat()
    {
        var table = OpenTable();

        var seat = table.Sit(Maya, "Maya R.");

        Assert.Equal(1, seat.Position);
        Assert.Equal("Maya R.", table.Seats[1].Name);
        Assert.Equal(2, table.Seats.Count);
    }

    [Fact]
    public void Sit_refuses_a_player_once_every_seat_is_taken()
    {
        var table = OpenTable();
        for (var i = table.Seats.Count; i < Table.MaxSeats; i++)
        {
            table.Sit(Guid.NewGuid(), $"Player {i}");
        }

        Assert.True(table.IsFull);
        Assert.Throws<TableRuleException>(() => table.Sit(Guid.NewGuid(), "Late"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("This name is far too long for a seat")]
    public void Sit_refuses_blank_or_long_names(string name)
    {
        var table = OpenTable();

        Assert.Throws<TableRuleException>(() => table.Sit(Guid.NewGuid(), name));
    }

    [Fact]
    public void Play_keeps_the_latest_card()
    {
        var table = OpenTable();

        table.Play(Maya, "3");
        table.Play(Maya, "8");

        Assert.Equal("8", table.PlayedCard(Maya)?.Label);
        Assert.Equal(1, table.PlayedCount);
    }

    [Fact]
    public void Play_refuses_a_card_from_another_deck()
    {
        var table = OpenTable();

        Assert.Throws<TableRuleException>(() => table.Play(Maya, "XL"));
    }

    [Fact]
    public void Play_refuses_someone_not_seated()
    {
        var table = OpenTable();

        Assert.Throws<TableRuleException>(() => table.Play(Guid.NewGuid(), "3"));
    }

    [Fact]
    public void TakeBack_removes_the_card()
    {
        var table = OpenTable();
        table.Play(Maya, "5");

        table.TakeBack(Maya);

        Assert.False(table.HasPlayed(Maya));
    }

    [Fact]
    public void Only_the_dealer_can_reveal()
    {
        var table = OpenTable();
        table.Play(Maya, "5");

        Assert.Throws<TableRuleException>(() => table.Reveal(Maya));
        Assert.False(table.IsRevealed);
    }

    [Fact]
    public void Reveal_needs_at_least_one_card()
    {
        var table = OpenTable();

        Assert.Throws<TableRuleException>(() => table.Reveal(Dealer));
    }

    [Fact]
    public void Reveal_turns_cards_face_up_and_sets_the_result()
    {
        var table = OpenTable();
        table.Play(Dealer, "3");
        table.Play(Maya, "5");

        var result = table.Reveal(Dealer);

        Assert.True(table.IsRevealed);
        Assert.Same(result, table.Result);
        Assert.Equal(4m, result.Average);
    }

    [Fact]
    public void Cards_cannot_change_after_the_reveal()
    {
        var table = OpenTable();
        table.Play(Maya, "5");
        table.Reveal(Dealer);

        Assert.Throws<TableRuleException>(() => table.Play(Maya, "8"));
        Assert.Throws<TableRuleException>(() => table.TakeBack(Maya));
    }

    [Fact]
    public void DealNewRound_clears_cards_and_result()
    {
        var table = OpenTable();
        table.Play(Maya, "5");
        table.Reveal(Dealer);

        table.DealNewRound(Dealer);

        Assert.False(table.IsRevealed);
        Assert.Null(table.Result);
        Assert.Equal(0, table.PlayedCount);
    }

    [Fact]
    public void Only_the_dealer_can_deal()
    {
        var table = OpenTable();

        Assert.Throws<TableRuleException>(() => table.DealNewRound(Maya));
    }

    [Fact]
    public void Leaving_removes_the_players_card()
    {
        var table = OpenTable();
        table.Play(Maya, "5");

        table.Leave(Maya);

        Assert.False(table.IsSeated(Maya));
        Assert.Equal(0, table.PlayedCount);
    }

    [Fact]
    public void When_the_dealer_leaves_the_next_player_clockwise_deals()
    {
        var table = OpenTable();
        var sam = Guid.NewGuid();
        table.Sit(sam, "Sam");
        table.Leave(Maya);

        table.Leave(Dealer);

        Assert.True(table.IsDealer(sam));
    }

    [Fact]
    public void PassDealer_goes_to_the_next_eligible_player_clockwise()
    {
        var table = OpenTable();
        var sam = Guid.NewGuid();
        table.Sit(sam, "Sam");

        var passed = table.PassDealer(id => id == sam);

        Assert.True(passed);
        Assert.True(table.IsDealer(sam));
        Assert.True(table.IsSeated(Dealer));
    }

    [Fact]
    public void PassDealer_changes_nothing_when_nobody_qualifies()
    {
        var table = OpenTable();

        var passed = table.PassDealer(_ => false);

        Assert.False(passed);
        Assert.True(table.IsDealer(Dealer));
    }

    [Fact]
    public void PassDealer_works_when_the_dealer_never_sat_down()
    {
        var table = Table.Open("K7QM-2XR", "Sprint refinement", DeckType.Fibonacci, Dealer);
        table.Sit(Maya, "Maya");

        Assert.True(table.PassDealer(_ => true));
        Assert.True(table.IsDealer(Maya));
    }

    [Fact]
    public void Leaving_when_not_seated_does_nothing()
    {
        var table = OpenTable();

        table.Leave(Guid.NewGuid());

        Assert.Equal(2, table.Seats.Count);
    }
}
