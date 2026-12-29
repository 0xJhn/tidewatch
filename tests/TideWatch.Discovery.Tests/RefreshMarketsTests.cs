using Microsoft.Extensions.Logging.Abstractions;
using TideWatch.Discovery.Application;
using TideWatch.Discovery.Tests.Fakes;

namespace TideWatch.Discovery.Tests;

public class RefreshMarketsTests
{
    private readonly FakeClock _clock = new();
    private readonly FakeStore _store = new();
    private readonly FakeMarket _market;
    private readonly RunLog _log = new();

    public RefreshMarketsTests() => _market = new FakeMarket(_clock);

    [Fact]
    public async Task Every_tracked_token_gets_a_snapshot_and_is_announced_again()
    {
        Track(65);

        await Run();

        Assert.Equal([30, 30, 5], _store.SnapshotMessages.Select(m => m.Snapshots.Count));
        Assert.Equal(65, _store.Snapshots.Count);
        Assert.Equal(65, _store.Observed.Distinct().Count());
        Assert.Equal(_clock.Now, _log.LastRefreshAt);
        Assert.Null(_log.LastRefreshError);
    }

    [Fact]
    public async Task A_token_that_is_no_longer_listed_becomes_the_quietest_but_stays_announced()
    {
        Track(2);
        _market.Unlisted.Add(Sample.Address(0));

        await Run();

        Assert.Equal([0, 100], _store.Tokens.Select(t => t.VolumeH24));
        Assert.Equal(2, _store.Observed.Count());
        Assert.Single(_store.Snapshots);
    }

    [Fact]
    public async Task Snapshots_older_than_the_retention_are_removed()
    {
        Track(1);
        await Run();
        _clock.Now = _clock.Now.AddHours(25);

        await Run();

        Assert.Equal(_clock.Now, Assert.Single(_store.Snapshots).TakenAt);
    }

    [Fact]
    public async Task A_failing_batch_costs_only_its_own_tokens()
    {
        Track(35);
        _market.Fails = batch => batch.Contains(Sample.Address(0));

        await Run();

        Assert.Equal(5, _store.Snapshots.Count);
        Assert.All(_store.Tokens, t => Assert.Equal(100, t.VolumeH24));
        Assert.Equal((_clock.Now, "market is down"), (_log.LastRefreshAt, _log.LastRefreshError));
    }

    [Fact]
    public async Task When_everything_fails_the_last_good_refresh_stays_on_record()
    {
        Track(1);
        await Run();
        var good = _clock.Now;
        _clock.Now = good.AddMinutes(5);
        _market.Fails = _ => true;

        await Run();

        Assert.Equal((good, "market is down"), (_log.LastRefreshAt, _log.LastRefreshError));
    }

    private void Track(int count) =>
        _store.Tokens.AddRange(Enumerable.Range(0, count).Select(n => Sample.Token(n, _clock.Now.AddDays(-1))));

    private Task Run() => new RefreshMarkets(
        _store, new MarketReader(_market, NullLogger<MarketReader>.Instance), new CatalogLock(), _log,
        new DiscoveryOptions(), _clock).RunAsync(default);
}
