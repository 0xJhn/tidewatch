using TideWatch.Trust.Domain;
using TideWatch.Trust.Tests.Fakes;

namespace TideWatch.Trust.Tests.Domain;

public class ScoringTests
{
    [Theory]
    [InlineData(Suspicion.Low)]
    [InlineData(Suspicion.Low, 1)]
    [InlineData(Suspicion.Medium, 2)]
    [InlineData(Suspicion.Medium, 1, 1)]
    [InlineData(Suspicion.Medium, 1, 2)]
    [InlineData(Suspicion.High, 2, 1, 1)]
    [InlineData(Suspicion.High, 2, 2, 1)]
    [InlineData(Suspicion.Medium, 9)] // one clue is never enough for High, even with a wild weight in config
    public void Weights_add_up_to_a_level(Suspicion expected, params int[] weights) =>
        Assert.Equal(expected, new SuspicionPolicy(new FlagThresholds()).Judge(
            [.. weights.Select((w, i) => new Flag($"{i}", "", "", w))]));

    [Fact]
    public void Trusted_share_follows_the_level() =>
        Assert.Equal([1m, 0.5m, 0m], Enum.GetValues<Suspicion>().Select(SuspicionPolicy.TrustedShare));

    [Fact]
    public void No_single_default_clue_reaches_High()
    {
        var t = new FlagThresholds();
        int[] weights = [t.RepeatTradersWeight, t.ThinLiquidityWeight, t.ExtremeThinLiquidityWeight, t.EmptyPoolWeight, t.FlatPriceWeight, t.BalancedTradesWeight, t.LinkedInsidersWeight];
        Assert.All(weights, w => Assert.InRange(w, 1, t.HighFrom - 1));
    }

    [Fact]
    public void A_normal_busy_token_is_Low_without_flags()
    {
        var verdict = Sample.Assessor.Assess(new Evidence(
            Sample.Market(), new TraderStats(500, 220, Sample.Noon), new InsiderStats(80, 10_000, Sample.Noon)));
        Assert.Equal(Suspicion.Low, verdict.Suspicion);
        Assert.Empty(verdict.Flags);
    }

    [Theory]
    [InlineData(1_999_999, Suspicion.Low)]
    [InlineData(2_000_000, Suspicion.Medium)]
    public void Trading_twenty_times_the_liquidity_is_Medium_by_itself(int volume, Suspicion expected)
    {
        var verdict = Sample.Assessor.Assess(new Evidence(Sample.Market(volume: volume, liquidity: 100_000)));
        Assert.Equal("thin-liquidity", Assert.Single(verdict.Flags).Code);
        Assert.Equal(expected, verdict.Suspicion);
    }

    [Fact]
    public void An_empty_pool_is_Medium_alone_and_High_with_any_other_clue()
    {
        var market = Sample.Market(volume: 5_000_000, liquidity: 0);
        var insiders = new InsiderStats(500, 1_000, Sample.Noon);
        Assert.Equal(Suspicion.Medium, Sample.Assessor.Assess(new Evidence(market)).Suspicion);
        Assert.Equal(Suspicion.High, Sample.Assessor.Assess(new Evidence(market, Insiders: insiders)).Suspicion);
    }

    [Fact]
    public void Snapshot_clues_alone_stop_at_Medium_and_a_deep_check_makes_it_High()
    {
        var market = Sample.FakedMarket();
        var traders = new TraderStats(1_000, 50, Sample.Noon);
        Assert.Equal(Suspicion.Medium, Sample.Assessor.Assess(new Evidence(market)).Suspicion);
        Assert.Equal(Suspicion.High, Sample.Assessor.Assess(new Evidence(market, traders)).Suspicion);
    }
}
