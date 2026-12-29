using TideWatch.Trust.Domain;
using TideWatch.Trust.Domain.Flags;
using TideWatch.Trust.Tests.Fakes;

namespace TideWatch.Trust.Tests.Domain;

public class FlagTests
{
    [Theory]
    [InlineData(599, 100, false)]
    [InlineData(600, 100, true)]
    [InlineData(601, 100, true)]
    [InlineData(99, 5, false)] // too few trades to mean anything
    [InlineData(100, 5, true)]
    [InlineData(500, 0, false)] // the source did not count traders
    public void Repeat_traders(int trades, int traders, bool flagged) =>
        AssertFlag(new RepeatTradersFlag(Sample.Thresholds), flagged, "repeat-traders",
            new Evidence(Sample.Market(), new TraderStats(trades, traders, Sample.Noon)));

    [Fact]
    public void Repeat_traders_needs_a_deep_check() =>
        Assert.Null(new RepeatTradersFlag(Sample.Thresholds).Check(new Evidence(Sample.Market())));

    [Theory]
    [InlineData(true, true)]
    [InlineData(false, false)]
    public void Wash_trading(bool reported, bool flagged) =>
        AssertFlag(new WashTradingFlag(Sample.Thresholds), flagged, "wash-trading",
            new Evidence(Sample.Market(), Wash: new WashReport(reported, Sample.Noon)));

    [Fact]
    public void The_detail_shows_the_numbers()
    {
        var flag = new RepeatTradersFlag(Sample.Thresholds).Check(
            new Evidence(Sample.Market(), new TraderStats(920, 100, Sample.Noon)));
        Assert.Equal("9.2 trades per trader in the last hour", flag!.Detail);
    }

    [Theory]
    [InlineData(49_999, 10_000, false)]
    [InlineData(50_000, 10_000, true)]
    [InlineData(50_001, 10_000, true)]
    [InlineData(4_999, 100, false)] // too little volume to mean anything
    [InlineData(5_000, 100, true)]
    [InlineData(50_000, 99, false)] // an empty pool is a clue of its own
    [InlineData(50_000, 0, false)]
    [InlineData(50_000, null, false)]
    public void Thin_liquidity(int volume, int? liquidity, bool flagged) =>
        AssertFlag(new ThinLiquidityFlag(Sample.Thresholds), flagged, "thin-liquidity",
            new Evidence(Sample.Market(volume: volume, liquidity: liquidity)));

    [Theory]
    [InlineData(5_000, 0, true)]
    [InlineData(5_000, 99, true)]
    [InlineData(5_000, 100, false)]
    [InlineData(4_999, 0, false)] // too little volume to mean anything
    [InlineData(50_000, null, false)] // not known, as for coins still in pump.fun's launch phase
    public void Empty_pool(int volume, int? liquidity, bool flagged) =>
        AssertFlag(new EmptyPoolFlag(Sample.Thresholds), flagged, "empty-pool",
            new Evidence(Sample.Market(volume: volume, liquidity: liquidity)));

    [Theory]
    [InlineData(10_000, 20_000, 0.99, true)]
    [InlineData(10_000, 20_000, -1.0, true)]
    [InlineData(10_000, 20_000, 1.01, false)]
    [InlineData(9_999, 20_000, 0.0, false)] // not busy for its liquidity
    [InlineData(10_001, 20_000, 0.0, true)]
    [InlineData(4_999, 100, 0.0, false)] // too little volume to mean anything
    [InlineData(10_000, 20_000, null, false)]
    [InlineData(10_000, null, 0.0, false)]
    public void Flat_price(int volume, int? liquidity, double? change, bool flagged) =>
        AssertFlag(new FlatPriceFlag(Sample.Thresholds), flagged, "flat-price",
            new Evidence(Sample.Market(volume: volume, liquidity: liquidity, priceChange: (decimal?)change)));

    [Theory]
    [InlineData(521, 479, false)]
    [InlineData(520, 480, true)]
    [InlineData(480, 520, true)]
    [InlineData(479, 521, false)]
    [InlineData(150, 149, false)] // too few trades to mean anything
    [InlineData(150, 150, true)]
    [InlineData(0, 0, false)]
    public void Balanced_trades(int buys, int sells, bool flagged) =>
        AssertFlag(new BalancedTradesFlag(Sample.Thresholds), flagged, "balanced-trades",
            new Evidence(Sample.Market(buys: buys, sells: sells)));

    [Fact]
    public void Balanced_trades_ignores_dust() =>
        Assert.Null(new BalancedTradesFlag(Sample.Thresholds).Check(
            new Evidence(Sample.Market(volume: 4_999, buys: 500, sells: 500))));

    [Theory]
    [InlineData(499, 10_000, false)]
    [InlineData(500, 10_000, true)]
    [InlineData(501, 10_000, true)]
    [InlineData(19, 100, false)] // too few wallets to mean anything
    [InlineData(20, 100, true)]
    [InlineData(null, 10_000, false)]
    [InlineData(500, null, false)]
    [InlineData(500, 0, false)]
    public void Linked_insiders(int? linked, int? holders, bool flagged) =>
        AssertFlag(new LinkedInsidersFlag(Sample.Thresholds), flagged, "linked-insiders",
            new Evidence(Sample.Market(), Insiders: new InsiderStats(linked, holders, Sample.Noon)));

    [Fact]
    public void Linked_insiders_needs_a_deep_check_and_some_volume()
    {
        var clue = new LinkedInsidersFlag(Sample.Thresholds);
        var insiders = new InsiderStats(500, 1_000, Sample.Noon);
        Assert.Null(clue.Check(new Evidence(Sample.Market())));
        Assert.Null(clue.Check(new Evidence(Sample.Market(volume: 4_999), Insiders: insiders)));
    }

    private static void AssertFlag(IVolumeFlag clue, bool flagged, string code, Evidence evidence)
    {
        var flag = clue.Check(evidence);
        Assert.Equal(flagged ? code : null, flag?.Code);
        Assert.True(flag is null || (flag.Weight > 0 && flag.Detail.Length > 0));
    }
}
