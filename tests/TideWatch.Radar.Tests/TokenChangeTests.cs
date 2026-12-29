using Microsoft.EntityFrameworkCore;
using TideWatch.Radar.Application;
using TideWatch.Radar.Domain.Tokens;
using TideWatch.Radar.Infrastructure;

namespace TideWatch.Radar.Tests;

public sealed class TokenChangeTests : IAsyncDisposable
{
    private readonly RadarHarness _radar = new();

    [Fact]
    public async Task Any_event_may_come_first_and_the_rest_completes_the_stub()
    {
        ITokenChange[] changes = [Make.Trust("a", 0.5), Make.Theme("a"), Make.Market("a", 100), Make.Profile("a", "Goat")];
        foreach (var change in changes)
        {
            await _radar.ApplyAsync(change);
        }

        var token = await TokenAsync("a");
        Assert.Equal(("Goat", "ai", 50.0), (token.Name, token.ThemeSlug, token.TrustedVolumeH1));
    }

    [Fact]
    public async Task Older_news_is_ignored_for_each_kind_on_its_own()
    {
        var old = FakeClock.Start.AddMinutes(-1);
        await _radar.ApplyAsync(
            Make.Market("a", 100), Make.Theme("a", "ai"), Make.Trust("a", 0), Make.Profile("a", "New"));
        await _radar.ApplyAsync(
            Make.Market("a", 7, at: old), Make.Theme("a", "cats", at: old), Make.Trust("a", 1, old), Make.Profile("a", "Old", old));

        var token = await TokenAsync("a");
        Assert.Equal((100.0, "ai", 0.0, "New"), (token.VolumeH1, token.ThemeSlug, token.TrustedShare, token.Name));
    }

    [Fact]
    public async Task A_duplicate_changes_nothing()
    {
        ITokenChange[] changes = [Make.Market("a"), Make.Theme("a"), Make.Trust("a", 0.5), Make.Profile("a")];

        Assert.True(await StoreAsync(changes));
        Assert.False(await StoreAsync([.. changes.Select(c => c is TrustChange ? Make.Trust("a", 0.5) : c)]));
    }

    [Fact]
    public async Task Messages_for_the_same_token_at_the_same_time_all_arrive()
    {
        await Task.WhenAll(Enumerable.Range(0, 24).Select(i => Task.Run(() => _radar.ApplyAsync((i % 4) switch
        {
            0 => Make.Market("a", volumeH1: i, at: FakeClock.Start.AddSeconds(i)),
            1 => Make.Theme("a", $"theme-{i}", at: FakeClock.Start.AddSeconds(i)),
            2 => Make.Trust("a", 0.5, FakeClock.Start.AddSeconds(i)),
            _ => Make.Profile("a", $"Name {i}", FakeClock.Start.AddSeconds(i)),
        }))));

        var token = await TokenAsync("a");
        Assert.Equal((20.0, "theme-21", 0.5, "Name 23"), (token.VolumeH1, token.ThemeSlug, token.TrustedShare, token.Name));
    }

    [Theory]
    [InlineData(5.0, null, 5.0)]
    [InlineData(5.0, 3.0, 3.0)]
    [InlineData(null, null, null)]
    public void Age_comes_from_the_traded_pair_first(double? profileAge, double? marketAge, double? expected)
    {
        var token = new TrackedToken("a");
        token.Apply(Make.Profile("a") with { PairCreatedAt = FakeClock.Start.AddHours(-profileAge ?? 0) });
        if (profileAge is null)
        {
            token.Apply(Make.Profile("a"));
        }

        token.Apply(Make.Market("a", ageHours: marketAge));

        Assert.Equal(expected, token.AgeHoursAt(FakeClock.Start));
    }

    public ValueTask DisposeAsync() => _radar.DisposeAsync();

    private Task<TrackedToken> TokenAsync(string address) =>
        _radar.QueryAsync<RadarDbContext, TrackedToken>(c => c.Tokens.SingleAsync(t => t.Address == address));

    private Task<bool> StoreAsync(ITokenChange[] changes) =>
        _radar.QueryAsync<ITokenStore, bool>(s => s.ApplyAsync(changes, default));
}
