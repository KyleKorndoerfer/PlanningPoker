using PlanningPoker.Core.Decks;
using PlanningPoker.Core.Rooms;
using PlanningPoker.Core.Tables;

namespace PlanningPoker.Core.Tests.Rooms;

public class TableServiceTests
{
    private static readonly Guid Dealer = Guid.NewGuid();
    private static readonly Guid Maya = Guid.NewGuid();

    private readonly ManualTimeProvider _time = new();
    private readonly TableService _service;
    private readonly string _code;

    public TableServiceTests()
    {
        _service = new TableService(_time);
        _code = _service.Open("Sprint refinement", DeckType.Fibonacci, Dealer);
        _service.Sit(_code, Dealer, "Kyle");
        _service.Sit(_code, Maya, "Maya");
    }

    [Fact]
    public void Open_returns_a_code_that_can_be_found_however_it_is_typed()
    {
        Assert.True(_service.Exists(_code));
        Assert.True(_service.Exists(_code.ToLowerInvariant().Replace("-", " ", StringComparison.Ordinal)));
        Assert.False(_service.Exists("K7QM-2XR"));
    }

    [Fact]
    public void View_of_an_unknown_table_is_null()
    {
        Assert.Null(_service.View("K7QM-2XR", Dealer));
    }

    [Fact]
    public void View_shows_your_own_card_but_hides_everyone_elses_until_the_reveal()
    {
        _service.Play(_code, Dealer, "3");
        _service.Play(_code, Maya, "8");

        var mayasView = _service.View(_code, Maya)!;

        var kyle = mayasView.Seats.Single(s => s.Name == "Kyle");
        var maya = mayasView.Seats.Single(s => s.IsYou);
        Assert.True(kyle.HasPlayed);
        Assert.Null(kyle.Card);
        Assert.Equal("8", maya.Card?.Label);
        Assert.Equal("8", mayasView.YourCard?.Label);
        Assert.Equal(2, mayasView.PlayedCount);
    }

    [Fact]
    public void View_shows_every_card_after_the_reveal()
    {
        _service.Play(_code, Dealer, "3");
        _service.Play(_code, Maya, "8");

        _service.Reveal(_code, Dealer);
        var mayasView = _service.View(_code, Maya)!;

        Assert.True(mayasView.IsRevealed);
        Assert.Equal("3", mayasView.Seats.Single(s => s.Name == "Kyle").Card?.Label);
        Assert.NotNull(mayasView.Result);
    }

    [Fact]
    public void View_says_who_the_dealer_is()
    {
        var mayasView = _service.View(_code, Maya)!;

        Assert.False(mayasView.YouAreDealer);
        Assert.True(mayasView.Seats.Single(s => s.Name == "Kyle").IsDealer);
    }

    [Fact]
    public void Every_change_bumps_the_version()
    {
        var before = _service.View(_code, Maya)!.Version;

        _service.Play(_code, Maya, "5");

        Assert.Equal(before + 1, _service.View(_code, Maya)!.Version);
    }

    [Fact]
    public void Watchers_hear_about_changes_until_they_stop_watching()
    {
        var calls = 0;
        var watch = _service.Watch(_code, () => calls++);

        _service.Play(_code, Maya, "5");
        watch.Dispose();
        _service.Play(_code, Maya, "8");

        Assert.Equal(1, calls);
    }

    [Fact]
    public void A_rule_violation_changes_nothing_and_notifies_nobody()
    {
        var calls = 0;
        using var watch = _service.Watch(_code, () => calls++);
        var before = _service.View(_code, Maya)!.Version;

        Assert.Throws<TableRuleException>(() => _service.Reveal(_code, Maya));

        Assert.Equal(0, calls);
        Assert.Equal(before, _service.View(_code, Maya)!.Version);
    }

    [Fact]
    public void Changing_an_unknown_table_says_it_has_closed()
    {
        var error = Assert.Throws<TableRuleException>(() => _service.Play("K7QM-2XR", Maya, "5"));

        Assert.Contains("closed", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Idle_tables_close_and_their_watchers_hear_about_it()
    {
        var calls = 0;
        using var watch = _service.Watch(_code, () => calls++);
        _time.Advance(TimeSpan.FromHours(3));

        var closed = _service.CloseIdleTables(TimeSpan.FromHours(2));

        Assert.Equal(1, closed);
        Assert.Equal(1, calls);
        Assert.False(_service.Exists(_code));
        Assert.Null(_service.View(_code, Maya));
    }

    [Fact]
    public void Activity_keeps_a_table_open()
    {
        _time.Advance(TimeSpan.FromMinutes(90));
        _service.Play(_code, Maya, "5");
        _time.Advance(TimeSpan.FromMinutes(90));

        var closed = _service.CloseIdleTables(TimeSpan.FromHours(2));

        Assert.Equal(0, closed);
        Assert.True(_service.Exists(_code));
    }

    [Fact]
    public async Task Many_players_playing_at_once_all_land()
    {
        var service = new TableService(_time);
        var dealer = Guid.NewGuid();
        var code = service.Open("Busy table", DeckType.Fibonacci, dealer);
        var players = Enumerable.Range(0, Table.MaxSeats).Select(_ => Guid.NewGuid()).ToList();

        await Task.WhenAll(players.Select((id, i) => Task.Run(() =>
        {
            service.Sit(code, id, $"Player {i}");
            service.Play(code, id, "5");
        }, TestContext.Current.CancellationToken)));

        var view = service.View(code, dealer)!;
        Assert.Equal(Table.MaxSeats, view.Seats.Count);
        Assert.Equal(Table.MaxSeats, view.PlayedCount);
    }
}
