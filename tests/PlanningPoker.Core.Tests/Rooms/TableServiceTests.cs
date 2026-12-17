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
        _service = new TableService(_time, TestAvatars.Catalog);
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
        var watch = _service.Watch(_code, Maya, () => calls++);

        _service.Play(_code, Maya, "5");
        watch.Dispose();
        _service.Play(_code, Maya, "8");

        Assert.Equal(1, calls);
    }

    [Fact]
    public void A_rule_violation_changes_nothing_and_notifies_nobody()
    {
        var calls = 0;
        using var watch = _service.Watch(_code, Maya, () => calls++);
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

    private static readonly TimeSpan IdleFor = TimeSpan.FromMinutes(30);
    private static readonly TimeSpan MaxQuiet = TimeSpan.FromHours(3);
    private static readonly TimeSpan Grace = TimeSpan.FromMinutes(2);

    [Fact]
    public void A_table_nobody_has_open_closes_after_the_idle_time()
    {
        _time.Advance(TimeSpan.FromMinutes(31));

        var closed = _service.CloseIdleTables(IdleFor, MaxQuiet);

        Assert.Equal(1, closed);
        Assert.False(_service.Exists(_code));
        Assert.Null(_service.View(_code, Maya));
    }

    [Fact]
    public void Playing_resets_the_idle_clock()
    {
        _time.Advance(TimeSpan.FromMinutes(20));
        _service.Play(_code, Maya, "5");
        _time.Advance(TimeSpan.FromMinutes(20));

        Assert.Equal(0, _service.CloseIdleTables(IdleFor, MaxQuiet));
    }

    [Fact]
    public void A_table_stays_open_while_someone_has_it_open()
    {
        using var watch = _service.Watch(_code, Maya, () => { });
        _time.Advance(TimeSpan.FromMinutes(90));

        Assert.Equal(0, _service.CloseIdleTables(IdleFor, MaxQuiet));
    }

    [Fact]
    public void The_idle_clock_starts_when_the_last_page_closes()
    {
        var watch = _service.Watch(_code, Maya, () => { });
        _time.Advance(TimeSpan.FromMinutes(90));
        watch.Dispose();
        _time.Advance(TimeSpan.FromMinutes(20));

        Assert.Equal(0, _service.CloseIdleTables(IdleFor, MaxQuiet));

        _time.Advance(TimeSpan.FromMinutes(11));

        Assert.Equal(1, _service.CloseIdleTables(IdleFor, MaxQuiet));
    }

    [Fact]
    public void A_forgotten_open_tab_closes_after_the_quiet_ceiling_and_watchers_hear_about_it()
    {
        var calls = 0;
        using var watch = _service.Watch(_code, Maya, () => calls++);
        _time.Advance(TimeSpan.FromHours(3) + TimeSpan.FromMinutes(1));

        var closed = _service.CloseIdleTables(IdleFor, MaxQuiet);

        Assert.Equal(1, closed);
        Assert.Equal(1, calls);
        Assert.Null(_service.View(_code, Maya));
    }

    [Fact]
    public void Players_with_no_page_open_show_as_away_to_others()
    {
        using var kylesPage = _service.Watch(_code, Dealer, () => { });

        var kylesView = _service.View(_code, Dealer)!;

        Assert.False(kylesView.Seats.Single(s => s.IsYou).IsAway);
        Assert.True(kylesView.Seats.Single(s => s.Name == "Maya").IsAway);
    }

    [Fact]
    public void Coming_back_clears_away_and_tells_everyone()
    {
        var kylesCalls = 0;
        using var kylesPage = _service.Watch(_code, Dealer, () => kylesCalls++);
        var mayasPage = _service.Watch(_code, Maya, () => { });
        mayasPage.Dispose();

        Assert.True(_service.View(_code, Dealer)!.Seats.Single(s => s.Name == "Maya").IsAway);

        using var mayasNewPage = _service.Watch(_code, Maya, () => { });

        Assert.False(_service.View(_code, Dealer)!.Seats.Single(s => s.Name == "Maya").IsAway);
        Assert.Equal(3, kylesCalls); // Maya arrived, left, and came back.
    }

    [Fact]
    public void A_dropped_connection_shows_away_and_reconnecting_clears_it()
    {
        using var kylesPage = _service.Watch(_code, Dealer, () => { });
        using var mayasPage = _service.Watch(_code, Maya, () => { });

        mayasPage.GoOffline();
        var whileDropped = _service.View(_code, Dealer)!.Seats.Single(s => s.Name == "Maya").IsAway;
        mayasPage.GoOnline();
        var afterReconnect = _service.View(_code, Dealer)!.Seats.Single(s => s.Name == "Maya").IsAway;

        Assert.True(whileDropped);
        Assert.False(afterReconnect);
    }

    [Fact]
    public void A_dropped_connection_counts_toward_the_grace_period()
    {
        using var kylesPage = _service.Watch(_code, Dealer, () => { });
        using var mayasPage = _service.Watch(_code, Maya, () => { });
        mayasPage.GoOffline();
        _time.Advance(TimeSpan.FromMinutes(3));

        Assert.Equal(1, _service.RemoveAwayPlayers(Grace));
    }

    [Fact]
    public void A_second_tab_closing_does_not_make_you_away()
    {
        using var firstTab = _service.Watch(_code, Maya, () => { });
        var secondTab = _service.Watch(_code, Maya, () => { });

        secondTab.Dispose();

        Assert.False(_service.View(_code, Dealer)!.Seats.Single(s => s.Name == "Maya").IsAway);
    }

    [Fact]
    public void A_refresh_inside_the_grace_period_keeps_your_seat()
    {
        var page = _service.Watch(_code, Maya, () => { });
        _service.Play(_code, Maya, "5");
        page.Dispose();
        _time.Advance(TimeSpan.FromSeconds(30));
        using var reloaded = _service.Watch(_code, Maya, () => { });
        _time.Advance(TimeSpan.FromMinutes(5));

        Assert.Equal(0, _service.RemoveAwayPlayers(Grace));
        Assert.Equal("5", _service.View(_code, Maya)!.YourCard?.Label);
    }

    [Fact]
    public void Players_away_longer_than_the_grace_period_lose_their_seat()
    {
        using var kylesPage = _service.Watch(_code, Dealer, () => { });
        _service.Watch(_code, Maya, () => { }).Dispose();
        _time.Advance(TimeSpan.FromMinutes(3));

        var removed = _service.RemoveAwayPlayers(Grace);

        Assert.Equal(1, removed);
        Assert.False(_service.View(_code, Maya)!.YouAreSeated);
        Assert.Single(_service.View(_code, Dealer)!.Seats);
    }

    [Fact]
    public void When_the_dealer_goes_away_for_good_the_next_player_deals()
    {
        using var mayasPage = _service.Watch(_code, Maya, () => { });
        _service.Watch(_code, Dealer, () => { }).Dispose();
        _time.Advance(TimeSpan.FromMinutes(3));

        _service.RemoveAwayPlayers(Grace);

        Assert.True(_service.View(_code, Maya)!.YouAreDealer);
    }

    private static readonly TimeSpan Handoff = TimeSpan.FromSeconds(10);

    [Fact]
    public void An_away_dealer_hands_over_after_ten_seconds_but_keeps_their_seat()
    {
        using var mayasPage = _service.Watch(_code, Maya, () => { });
        var kylesPage = _service.Watch(_code, Dealer, () => { });
        _service.Play(_code, Dealer, "5");
        kylesPage.Dispose();
        _time.Advance(TimeSpan.FromSeconds(11));

        var passed = _service.PassDealerFromAwayDealers(Handoff);

        var mayasView = _service.View(_code, Maya)!;
        Assert.Equal(1, passed);
        Assert.True(mayasView.YouAreDealer);
        Assert.Equal(2, mayasView.Seats.Count);
        Assert.True(_service.View(_code, Dealer)!.YouAreSeated);
        Assert.Equal("5", _service.View(_code, Dealer)!.YourCard?.Label);
    }

    [Fact]
    public void A_dealer_back_within_ten_seconds_stays_dealer()
    {
        using var mayasPage = _service.Watch(_code, Maya, () => { });
        _service.Watch(_code, Dealer, () => { }).Dispose();
        _time.Advance(TimeSpan.FromSeconds(5));
        using var kylesNewPage = _service.Watch(_code, Dealer, () => { });
        _time.Advance(TimeSpan.FromSeconds(30));

        Assert.Equal(0, _service.PassDealerFromAwayDealers(Handoff));
        Assert.True(_service.View(_code, Dealer)!.YouAreDealer);
    }

    [Fact]
    public void The_dealer_role_skips_players_who_are_also_away()
    {
        var sam = Guid.NewGuid();
        _service.Sit(_code, sam, "Sam");
        using var samsPage = _service.Watch(_code, sam, () => { });
        _service.Watch(_code, Dealer, () => { }).Dispose();
        _time.Advance(TimeSpan.FromSeconds(11));

        _service.PassDealerFromAwayDealers(Handoff);

        // Maya sits next to Kyle but has no page open, so Sam gets the role.
        Assert.True(_service.View(_code, sam)!.YouAreDealer);
    }

    [Fact]
    public void Nobody_takes_over_when_nobody_else_is_connected()
    {
        _service.Watch(_code, Dealer, () => { }).Dispose();
        _time.Advance(TimeSpan.FromSeconds(11));

        Assert.Equal(0, _service.PassDealerFromAwayDealers(Handoff));
    }

    [Fact]
    public void A_returning_dealer_does_not_get_the_role_back()
    {
        using var mayasPage = _service.Watch(_code, Maya, () => { });
        _service.Watch(_code, Dealer, () => { }).Dispose();
        _time.Advance(TimeSpan.FromSeconds(11));
        _service.PassDealerFromAwayDealers(Handoff);

        using var kylesNewPage = _service.Watch(_code, Dealer, () => { });

        Assert.False(_service.View(_code, Dealer)!.YouAreDealer);
        Assert.True(_service.View(_code, Maya)!.YouAreDealer);
    }

    [Fact]
    public void A_seated_player_never_seen_connected_gets_the_full_grace_period()
    {
        using var kylesPage = _service.Watch(_code, Dealer, () => { });

        Assert.Equal(0, _service.RemoveAwayPlayers(Grace));

        _time.Advance(TimeSpan.FromMinutes(3));

        Assert.Equal(1, _service.RemoveAwayPlayers(Grace));
    }

    [Fact]
    public async Task Many_players_playing_at_once_all_land()
    {
        var service = new TableService(_time, TestAvatars.Catalog);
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

    [Fact]
    public void New_tables_use_the_default_avatar_pack()
    {
        var view = _service.View(_code, Maya)!;

        Assert.Same(TestAvatars.Regulars, view.AvatarPack);
    }

    [Fact]
    public void Open_uses_the_avatar_pack_the_dealer_chose()
    {
        var service = new TableService(_time, TestAvatars.TwoPacks);
        var code = service.Open("Dog table", DeckType.Fibonacci, Dealer, "dogs");

        service.Sit(code, Maya, "Maya", "beagle");

        var view = service.View(code, Dealer)!;
        Assert.Same(TestAvatars.Dogs, view.AvatarPack);
        Assert.Equal("/avatars/dogs/beagle.svg", view.Seats.Single(s => s.Name == "Maya").AvatarUrl);
    }

    [Fact]
    public void Avatars_from_another_pack_are_refused()
    {
        var service = new TableService(_time, TestAvatars.TwoPacks);
        var code = service.Open("Dog table", DeckType.Fibonacci, Dealer, "dogs");

        Assert.Throws<TableRuleException>(() => service.Sit(code, Maya, "Maya", "01"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("no-such-pack")]
    public void Open_without_a_known_pack_uses_the_default(string? packId)
    {
        var service = new TableService(_time, TestAvatars.TwoPacks);
        var code = service.Open("Table", DeckType.Fibonacci, Dealer, packId);

        Assert.Same(TestAvatars.Regulars, service.View(code, Dealer)!.AvatarPack);
    }

    [Fact]
    public void View_resolves_avatar_urls_and_shows_initials_otherwise()
    {
        _service.Sit(_code, Maya, "Maya", "02");

        var kylesView = _service.View(_code, Dealer)!;

        Assert.Equal("/avatars/regulars/02.svg", kylesView.Seats.Single(s => s.Name == "Maya").AvatarUrl);
        Assert.Null(kylesView.Seats.Single(s => s.IsYou).AvatarUrl);
        Assert.Null(kylesView.YourAvatarId);
        Assert.Equal("02", _service.View(_code, Maya)!.YourAvatarId);
    }

    [Fact]
    public void ChangeAvatar_tells_every_watcher()
    {
        var kyleNotified = 0;
        using var kylesPage = _service.Watch(_code, Dealer, () => kyleNotified++);
        var before = _service.View(_code, Dealer)!.Version;

        _service.ChangeAvatar(_code, Maya, "03");

        var after = _service.View(_code, Dealer)!;
        Assert.Equal(1, kyleNotified);
        Assert.True(after.Version > before);
        Assert.Equal("/avatars/regulars/03.svg", after.Seats.Single(s => s.Name == "Maya").AvatarUrl);
    }

    [Fact]
    public void Unknown_avatars_are_refused_with_a_friendly_message()
    {
        var ex = Assert.Throws<TableRuleException>(() => _service.Sit(_code, Maya, "Maya", "99"));
        Assert.Throws<TableRuleException>(() => _service.ChangeAvatar(_code, Maya, "../01"));

        Assert.Contains("avatar", ex.Message, StringComparison.OrdinalIgnoreCase);
    }
}

