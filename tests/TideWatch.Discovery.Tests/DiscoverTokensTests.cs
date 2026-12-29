using Microsoft.Extensions.Logging.Abstractions;
using TideWatch.Discovery.Application;
using TideWatch.Discovery.Contracts;
using TideWatch.Discovery.Domain;
using TideWatch.Discovery.Tests.Fakes;

namespace TideWatch.Discovery.Tests;

public class DiscoverTokensTests
{
    private readonly FakeClock _clock = new();
    private readonly FakeStore _store = new();
    private readonly FakeMarket _market;
    private readonly RunLog _log = new();

    public DiscoverTokensTests() => _market = new FakeMarket(_clock);

    [Fact]
    public async Task New_tokens_are_tracked_and_announced_with_one_snapshot_message_per_batch()
    {
        await Run(Sample.Candidates(0, 65));

        Assert.Equal([30, 30, 5], _market.BatchSizes);
        Assert.Equal(65, _store.Tokens.Count);
        Assert.Equal(65, _store.Snapshots.Count);
        Assert.Equal(65, _store.Observed.Distinct().Count());
        Assert.Equal([30, 30, 5], _store.SnapshotMessages.Select(m => m.Snapshots.Count));
        Assert.Equal(new SourceStatus("test", _clock.Now, 65, null), Assert.Single(_log.Sources));
    }

    [Fact]
    public async Task A_known_token_is_announced_only_when_it_changed()
    {
        await Run([new(Sample.Address(1)), new(Sample.Address(2))]);
        _store.Events.Clear();

        await Run([new(Sample.Address(1), ThemeHint: "ai"), new(Sample.Address(2))]);

        var observed = Assert.IsType<TokenObserved>(Assert.Single(_store.Events));
        Assert.Equal((Sample.Address(1), "ai"), (observed.TokenAddress, observed.ThemeHint));
    }

    [Fact]
    public async Task A_token_the_market_does_not_know_is_left_out()
    {
        _market.Unlisted.Add(Sample.Address(0));

        await Run(Sample.Candidates(0, 1));

        Assert.Empty(_store.Tokens);
        Assert.Empty(_store.Events);
    }

    [Fact]
    public async Task Stablecoins_and_wrapped_coins_are_never_tracked()
    {
        const string sol = "So11111111111111111111111111111111111111112";

        await Run([new(sol), new(Sample.Address(1))]);

        Assert.Equal([Sample.Address(1)], _store.Tokens.Select(t => t.Address));
    }

    [Fact]
    public async Task Coins_that_hardly_trade_are_not_followed()
    {
        _market.Volumes[Sample.Address(0)] = 4_999;
        _market.Volumes[Sample.Address(1)] = 5_000;
        await UseCase(new DiscoveryOptions { MinVolumeH24 = 5_000 })
            .RunAsync(new FakeSource("test", () => Sample.Candidates(0, 2)), default);
        Assert.Equal([Sample.Address(1)], _store.Tokens.Select(t => t.Address));
    }

    [Fact]
    public async Task Coins_from_the_flow_service_are_a_source_like_any_other()
    {
        var message = new CoinsSpotted([new(Sample.Address(0), "https://images.example/a.png")], _clock.Now);
        await CoinsSpottedHandler.Handle(message, UseCase(), default);
        Assert.Equal("https://images.example/a.png", Assert.Single(_store.Tokens).ImageUrl);
        Assert.Equal("smart-money", Assert.Single(_log.Sources).Name);
    }

    [Fact]
    public async Task A_full_list_drops_the_quietest_token_and_stays_silent_about_it()
    {
        _store.Tokens.Add(Sample.Token(1, _clock.Now.AddDays(-1), volume: 1));
        _store.Tokens.Add(Sample.Token(2, _clock.Now.AddDays(-1), volume: 500));

        await Run([new(Sample.Address(1), ThemeHint: "ai"), new(Sample.Address(3))], maxTracked: 2);

        Assert.Equal([Sample.Address(2), Sample.Address(3)], _store.Tokens.Select(t => t.Address));
        Assert.Equal([Sample.Address(3)], _store.Observed);
    }

    [Fact]
    public async Task A_newcomer_that_does_not_fit_is_neither_saved_nor_announced()
    {
        _market.Volumes[Sample.Address(0)] = 1;

        await Run(Sample.Candidates(0, 2), maxTracked: 1);

        Assert.Equal([Sample.Address(1)], _store.Tokens.Select(t => t.Address));
        Assert.Equal([Sample.Address(1)], _store.Observed);
        Assert.Equal([Sample.Address(1)], _store.Snapshots.Select(s => s.TokenAddress));
        Assert.Equal([1], _store.SnapshotMessages.Select(m => m.Snapshots.Count));
    }

    [Fact]
    public async Task A_failing_source_is_recorded_and_does_not_block_the_next_one()
    {
        var broken = new FakeSource("broken", () => throw new HttpRequestException("source is down"));

        await Assert.ThrowsAsync<HttpRequestException>(() => UseCase().RunAsync(broken, default));
        await Run(Sample.Candidates(0, 1));

        Assert.Equal(
            [new("broken", _clock.Now, 0, "source is down"), new("test", _clock.Now, 1, null)], _log.Sources);
        Assert.Single(_store.Tokens);
    }

    [Fact]
    public async Task A_failing_batch_keeps_the_others_and_shows_in_the_status()
    {
        _market.Fails = batch => batch.Contains(Sample.Address(0));

        await Run(Sample.Candidates(0, 35));

        Assert.Equal(5, _store.Tokens.Count);
        Assert.Equal("market is down", Assert.Single(_log.Sources).LastError);
    }

    private Task Run(IReadOnlyList<TokenCandidate> candidates, int maxTracked = 400) =>
        UseCase(new DiscoveryOptions { MaxTracked = maxTracked }).RunAsync(new FakeSource("test", () => candidates), default);

    private DiscoverTokens UseCase(DiscoveryOptions? options = null) => new(
        _store, new MarketReader(_market, NullLogger<MarketReader>.Instance), new CatalogLock(), _log,
        options ?? new DiscoveryOptions(), _clock);
}
