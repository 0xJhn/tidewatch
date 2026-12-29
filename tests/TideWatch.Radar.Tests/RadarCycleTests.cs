using Microsoft.EntityFrameworkCore;
using TideWatch.Radar.Application.Queries;
using TideWatch.Radar.Domain.Stages;
using TideWatch.Radar.Domain.Tokens;
using TideWatch.Radar.Infrastructure;

namespace TideWatch.Radar.Tests;

public sealed class RadarCycleTests : IAsyncDisposable
{
    private static readonly TimeSpan Minute = TimeSpan.FromMinutes(1);

    private readonly RadarHarness _radar = new();

    [Fact]
    public async Task Records_only_when_something_changed()
    {
        await _radar.RunCycleAsync();
        Assert.Empty(_radar.Updates);

        await _radar.TurnAsync(Minute, () => Coins("ai", 3));
        await _radar.TurnAsync(Minute);

        Assert.Single(_radar.Updates);
        Assert.Equal(1, (await _radar.QueryAsync<TimelineQuery, Timeline>(q => q.GetAsync(default))).Points);
    }

    [Fact]
    public async Task Ranks_by_growth_with_quiet_last_and_without_unsorted()
    {
        await _radar.TurnAsync(Minute,
        () => [
            .. Coins("slow", 3, volumeH1: 100), .. Coins("fast", 3, volumeH1: 300),
            .. Coins("tiny", 1, volumeH1: 9000), .. Coins("unsorted", 4, volumeH1: 50), Make.Market("no-theme-yet", 25),
        ]);

        var radar = await _radar.RadarAsync();

        Assert.Equal(["fast", "slow", "tiny"], radar.Themes.Select(t => t.Slug));
        Assert.Equal(Stage.Quiet, radar.Themes[2].Stage);
        Assert.Equal((12, 10_425.0), (radar.TokensTracked, radar.RawVolumeH1));
        Assert.True(radar.IsLive);
    }

    [Fact]
    public async Task Market_data_older_than_thirty_minutes_is_ignored()
    {
        await _radar.TurnAsync(TimeSpan.Zero, () => Coins("ai", 3));
        await _radar.TurnAsync(TimeSpan.FromMinutes(31), () => Coins("cats", 3, at: FakeClock.Start.AddMinutes(1)));

        var radar = await _radar.RadarAsync();

        Assert.Equal(3, radar.TokensTracked);
        var stale = radar.Themes.Single(t => t.Slug == "ai");
        Assert.Equal((0, 0.0, Stage.Quiet), (stale.TokenCount, stale.RawVolumeH1, stale.Stage));
    }

    [Fact]
    public async Task A_renamed_theme_shows_its_newest_name()
    {
        await _radar.TurnAsync(Minute,
        () => [
            Make.Theme("a", name: "Old"), Make.Theme("b", name: "New", at: FakeClock.Start.AddSeconds(1)),
        ]);

        Assert.Equal("New", Assert.Single((await _radar.RadarAsync()).Themes).Name);
    }

    [Fact]
    public async Task A_stage_that_holds_raises_one_signal_and_grades_it_against_the_volume_leader()
    {
        await RaiseHeatingAsync();
        var signal = Assert.Single(_radar.Raised);
        Assert.Equal(("ai", Stage.Steady, Stage.Heating), (signal.ThemeSlug, signal.From, signal.To));
        Assert.Equal((0, 1), await GradedAndPendingAsync());

        // An hour later the theme is up 20% and the theme with the most volume lost 10%.
        await _radar.TurnAsync(TimeSpan.FromHours(1), () => [.. Coins("ai", 3, 300, price: 1.2), .. Coins("whale", 3, 90_000, price: 0.9)]);

        var card = await _radar.ReportCardAsync();
        var hour = card.Horizons.Single(h => h.HorizonHours == 1);
        Assert.Equal((1, 0), (card.Graded, card.Pending));
        Assert.Equal((1, 1, 100.0, 0.0), (hour.Signals, hour.Right, hour.HitRate, hour.BaselineHitRate));
        Assert.Equal(20, hour.MedianPriceChange!.Value, 6);
        Assert.Equal(-10, hour.BaselineMedianPriceChange!.Value, 6);
        Assert.Null(card.Horizons.Single(h => h.HorizonHours == 24).HitRate);

        var stored = await _radar.QueryAsync<SignalsQuery, Page<SignalView>>(q => q.GetAsync(0, 50, default));
        var outcome = Assert.Single(stored.Items.Single(s => s.Id == signal.Id).Outcomes);
        Assert.True(outcome.WasRight);
    }

    [Fact]
    public async Task An_outcome_without_enough_fresh_prices_stays_ungraded()
    {
        await RaiseHeatingAsync();

        // One of three coins still has a price after an hour. After a day it is too late to look again.
        await _radar.TurnAsync(TimeSpan.FromHours(1), () => Coins("ai", 1, price: 5));
        await _radar.TurnAsync(TimeSpan.FromHours(2), () => Coins("ai", 3, price: 5));

        var card = await _radar.ReportCardAsync();
        Assert.Equal((0, 1), (card.Graded, card.Pending));
        Assert.All(card.Horizons, h => Assert.Null(h.HitRate));
    }

    [Fact]
    public async Task An_outcome_is_not_graded_long_after_it_was_due()
    {
        await RaiseHeatingAsync();
        await _radar.TurnAsync(TimeSpan.FromHours(1) + TimeSpan.FromMinutes(11), () => Coins("ai", 3, price: 5));

        Assert.Equal((0, 1), await GradedAndPendingAsync());
    }

    [Fact]
    public async Task Rewind_answers_with_the_numbers_of_that_moment()
    {
        await _radar.TurnAsync(TimeSpan.Zero, () => [Make.Profile("ai-0", "Goat"), .. Coins("ai", 3, 100)]);
        await _radar.TurnAsync(Minute, () => Coins("ai", 3, 200));
        await _radar.TurnAsync(Minute, () => [.. Coins("ai", 3, 400), .. Coins("late", 3, 100)]);

        var at = FakeClock.Start.AddSeconds(90);
        var radar = await _radar.RadarAsync(at);
        var theme = (await _radar.ThemeAsync("ai", at))!;

        Assert.Equal((FakeClock.Start + Minute, false, 600.0), (radar.AsOf, radar.IsLive, radar.RawVolumeH1));
        Assert.Equal([300, 600], Assert.Single(radar.Themes).Sparkline);
        Assert.Equal((radar.AsOf, 600.0), (theme.AsOf, theme.RawVolumeH1));
        Assert.Equal([300, 600], theme.History.Select(h => h.RawVolumeH1));
        Assert.Equal([300, 600], theme.Sparkline);
        Assert.Equal([200, 200, 200], theme.Tokens.Select(t => t.VolumeH1));
        Assert.Contains(theme.Tokens, t => t is { Name: "Goat", AgeHours: 100 });
        Assert.Null(await _radar.ThemeAsync("late", at));
        Assert.Empty((await _radar.RadarAsync(FakeClock.Start.AddDays(-1))).Themes);
    }

    [Fact]
    public async Task Keeps_the_twenty_busiest_tokens_of_a_theme()
    {
        await _radar.TurnAsync(Minute, () => [.. Enumerable.Range(1, 25).SelectMany(i => new ITokenChange[]
        {
            Make.Theme($"t{i}"), Make.Market($"t{i}", volumeH1: i),
        })]);

        var theme = (await _radar.ThemeAsync("ai"))!;

        Assert.Equal(25, theme.TokenCount);
        Assert.Equal(Enumerable.Range(6, 20).Reverse().Select(i => (double)i), theme.Tokens.Select(t => t.VolumeH1));
    }

    [Fact]
    public async Task Old_moments_thin_out_to_quarters_and_disappear_after_a_week()
    {
        await _radar.TurnAsync(TimeSpan.Zero, () => Coins("ai", 3));
        await _radar.TurnAsync(Minute, () => Coins("ai", 3));
        Assert.Equal(2, await MomentsAsync());

        await _radar.TurnAsync(TimeSpan.FromHours(6));
        Assert.Equal(1, await MomentsAsync());

        await _radar.TurnAsync(TimeSpan.FromDays(7));
        Assert.Equal(0, await MomentsAsync());
        Assert.Equal(0, await _radar.QueryAsync<RadarDbContext, int>(c => c.ThemeSnapshots.CountAsync()));
    }

    [Theory]
    [InlineData(5)]
    [InlineData(24)]
    [InlineData(361)]
    public void A_sparkline_has_at_most_24_points_from_first_to_last(int count)
    {
        var line = SparklineQuery.Thin([.. Enumerable.Range(0, count).Select(i => (double)i)]);

        Assert.Equal(Math.Min(count, 24), line.Count);
        Assert.Equal((0.0, count - 1.0), (line[0], line[^1]));
    }

    public ValueTask DisposeAsync() => _radar.DisposeAsync();

    /// <summary>Steady while warming up, then two snapshots at three times normal.</summary>
    private async Task RaiseHeatingAsync()
    {
        ITokenChange[] Whale() => Coins("whale", 3, 90_000);
        await _radar.TurnAsync(TimeSpan.Zero, () => [.. Coins("ai", 3), .. Whale()]);
        await _radar.TurnAsync(TimeSpan.FromMinutes(10), () => [.. Coins("ai", 3, 300), .. Whale()]);
        Assert.Empty(_radar.Raised);
        await _radar.TurnAsync(Minute, () => [.. Coins("ai", 3, 301), .. Whale()]);
    }

    private async Task<(int, int)> GradedAndPendingAsync()
    {
        var card = await _radar.ReportCardAsync();
        return (card.Graded, card.Pending);
    }

    private Task<int> MomentsAsync() => _radar.QueryAsync<RadarDbContext, int>(c => c.Moments.CountAsync());

    /// <summary>Coins whose normal hour is 100.</summary>
    private ITokenChange[] Coins(
        string slug, int count, double volumeH1 = 100, double price = 1, DateTimeOffset? at = null) =>
    [
        .. Enumerable.Range(0, count).SelectMany(i => new ITokenChange[]
        {
            Make.Theme($"{slug}-{i}", slug),
            Make.Market($"{slug}-{i}", volumeH1, volumeH1 + 2300, price, at: at ?? _radar.Clock.Now),
        }),
    ];
}
