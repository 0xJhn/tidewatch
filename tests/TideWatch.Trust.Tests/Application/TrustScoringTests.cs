using Microsoft.EntityFrameworkCore;
using TideWatch.ServiceDefaults.Persistence;
using TideWatch.Trust.Application;
using TideWatch.Trust.Contracts;
using TideWatch.Trust.Domain;
using TideWatch.Trust.Infrastructure;
using TideWatch.Trust.Tests.Fakes;

namespace TideWatch.Trust.Tests.Application;

/// <summary>The use case together with its real store, on EF's in-memory provider.</summary>
public class TrustScoringTests
{
    private readonly DbContextOptions<TrustDbContext> _database =
        new DbContextOptionsBuilder<TrustDbContext>().UseInMemoryDatabase($"{Guid.NewGuid()}").Options;
    private readonly FakeClock _clock = new();
    private readonly List<TrustScored> _published = [];

    [Fact]
    public async Task Every_token_in_a_snapshot_is_scored_saved_and_announced()
    {
        await RecordAsync(("good", Sample.Market()), ("bad", Sample.FakedMarket()));

        Assert.Equal([("good", Suspicion.Low, 1m), ("bad", Suspicion.Medium, 0.5m)],
            _published.Select(e => (e.TokenAddress, e.Suspicion, e.TrustedShare)));
        await using var context = new TrustDbContext(_database);
        Assert.Equal(3, (await context.Tokens.SingleAsync(t => t.TokenAddress == "bad")).Flags.Count);
    }

    [Fact]
    public async Task A_repeated_event_changes_and_announces_nothing()
    {
        await RecordAsync(("token", Sample.Market()));
        await RecordAsync(("token", Sample.FakedMarket()));
        Assert.Single(_published);
    }

    [Fact]
    public async Task Deep_evidence_is_kept_across_snapshots_until_it_expires()
    {
        await RecordAsync(("token", Sample.FakedMarket()));
        await Scoring().RecordEvidenceAsync(
            new Dictionary<string, IDeepEvidence>
            {
                ["token"] = new TraderStats(1_000, 50, _clock.Now),
                ["unknown"] = new TraderStats(1_000, 50, _clock.Now),
            }, CancellationToken.None);
        Assert.Equal(Suspicion.High, _published[^1].Suspicion);

        _clock.Now = Sample.Noon.AddMinutes(59);
        await RecordAsync(("token", Sample.FakedMarket(_clock.Now)));
        Assert.Equal(Suspicion.High, _published[^1].Suspicion);

        _clock.Now = Sample.Noon.AddMinutes(60);
        await RecordAsync(("token", Sample.FakedMarket(_clock.Now)));
        Assert.Equal(Suspicion.Medium, _published[^1].Suspicion);
    }

    [Fact]
    public async Task Two_writers_cannot_silently_overwrite_each_other()
    {
        await RecordAsync(("token", Sample.Market()));
        await using var slow = new TrustDbContext(_database);
        (await slow.Tokens.SingleAsync()).Rescore(Sample.Assessor, new RescoreRules(), _clock.Now);
        await RecordAsync(("token", Sample.FakedMarket(Sample.Noon.AddMinutes(1))));
        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => slow.SaveChangesAsync());
    }

    [Fact]
    public async Task Candidates_are_the_recently_seen_tokens()
    {
        await RecordAsync(("old", Sample.Market(Sample.Noon.AddMinutes(-20))));
        await RecordAsync(("new", Sample.FakedMarket()));
        await Scoring().RecordEvidenceAsync(
            new Dictionary<string, IDeepEvidence> { ["new"] = new InsiderStats(1, 2, _clock.Now) }, CancellationToken.None);

        await using var context = new TrustDbContext(_database);
        var candidate = Assert.Single(await new DeepCheckCandidates(context)
            .SeenSinceAsync(Sample.Noon.AddMinutes(-15), CancellationToken.None));
        Assert.Equal(new("new", "pool", 90_000, 3, _clock.Now), candidate);
    }

    private Task RecordAsync(params (string Address, MarketActivity Market)[] activity) =>
        Scoring().RecordMarketAsync(activity.ToDictionary(a => a.Address, a => a.Market), CancellationToken.None);

    private TrustScoring Scoring()
    {
        var context = new TrustDbContext(_database);
        return new TrustScoring(
            new TrustStore(context, new FakeOutbox(context, _published)), Sample.Assessor, new RescoreRules(), _clock);
    }

    private sealed class FakeOutbox(TrustDbContext context, List<TrustScored> published) : IEventOutbox<TrustDbContext>
    {
        public async Task SaveAndPublishAsync(IEnumerable<object> events, CancellationToken cancellationToken)
        {
            await context.SaveChangesAsync(cancellationToken);
            published.AddRange(events.Cast<TrustScored>());
        }
    }
}
