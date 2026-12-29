using TideWatch.Flow.Domain;
using TideWatch.Flow.Domain.Coins;
using TideWatch.Flow.Domain.Coins.Checks;
using TideWatch.Flow.Tests.Fakes;

namespace TideWatch.Flow.Tests.Domain;

public class CoinTests
{
    private static readonly CoinInspector Inspector = new(
    [
        new WashTradingCheck(), new LiquidityCheck(), new AuthorityCheck(), new CreatorHoldingCheck(),
        new CreatorRecordCheck(), new CopycatCheck(), .. ShareCheck.Defaults,
    ]);

    [Fact]
    public void A_coin_that_passes_everything_is_clean()
    {
        var inspection = Inspector.Inspect(Sample.GoodCoin());
        Assert.Equal(CoinVerdict.Clean, inspection.Verdict);
        Assert.Equal(11, inspection.Checks.Count);
    }

    [Fact]
    public void Knowing_nothing_is_not_the_same_as_clean()
    {
        var inspection = Inspector.Inspect(Sample.Coin());
        Assert.Equal(CoinVerdict.Unknown, inspection.Verdict);
        Assert.Empty(inspection.Checks);
    }

    [Fact]
    public void One_failure_is_enough_for_risky_and_comes_first()
    {
        var inspection = Inspector.Inspect(Sample.GoodCoin() with { IsWashTraded = true });
        Assert.Equal((CoinVerdict.Risky, "wash-trading"), (inspection.Verdict, inspection.Checks[0].Code));
    }

    [Fact]
    public void One_warning_is_normal_and_two_ask_for_care()
    {
        var one = Sample.GoodCoin() with { Top10Share = 0.3m };
        Assert.Equal(CoinVerdict.Clean, Inspector.Inspect(one).Verdict);
        Assert.Equal(CoinVerdict.Careful, Inspector.Inspect(one with { LiquidityUsd = 20_000 }).Verdict);
    }

    [Theory]
    [InlineData(9_999, CheckLevel.Fail)]
    [InlineData(10_000, CheckLevel.Warn)]
    [InlineData(50_000, CheckLevel.Pass)]
    public void Liquidity(int liquidity, CheckLevel level) =>
        Assert.Equal(level, new LiquidityCheck().Run(Sample.Coin() with { LiquidityUsd = liquidity })!.Level);

    [Fact]
    public void Liquidity_says_nothing_about_a_coin_on_its_launch_curve() =>
        Assert.Null(new LiquidityCheck().Run(Sample.Coin() with { LiquidityUsd = 1, Progress = 0.5m }));

    [Theory]
    [InlineData(true, true, CheckLevel.Pass)]
    [InlineData(false, null, CheckLevel.Fail)]
    [InlineData(true, false, CheckLevel.Fail)]
    [InlineData(true, null, null)]
    public void Creator_powers(bool? mint, bool? freeze, CheckLevel? level) =>
        Assert.Equal(level, new AuthorityCheck().Run(Sample.Coin() with { MintRevoked = mint, FreezeRevoked = freeze })?.Level);

    [Theory]
    [InlineData(1, 0, CheckLevel.Pass)]
    [InlineData(5, 0.01, CheckLevel.Warn)]
    [InlineData(20, 0.01, CheckLevel.Fail)]
    [InlineData(200, 0.3, CheckLevel.Pass)]
    public void Creators_who_never_finish_a_launch_stand_out(int coins, double graduated, CheckLevel level) =>
        Assert.Equal(level, new CreatorRecordCheck().Run(
            Sample.Coin() with { CreatorCoins = coins, CreatorGraduatedShare = (decimal)graduated })!.Level);

    [Fact]
    public void Texts_do_not_depend_on_the_language_of_the_computer()
    {
        var check = ShareCheck.Defaults[0].Run(Sample.Coin() with { Top10Share = 0.234m })!;
        Assert.Equal("23% of the supply sits with the ten biggest wallets", check.Detail);
    }

    [Fact]
    public void Gaps_are_filled_from_the_list_without_replacing_fresher_facts()
    {
        var coin = (Sample.Coin() with { IsWashTraded = false }).WithGapsFrom(Sample.Coin() with { IsWashTraded = true, RugRisk = 0.2m });
        Assert.Equal((false, 0.2m), (coin.IsWashTraded, coin.RugRisk));
    }

    public static TheoryData<string, decimal[]> Charts => new()
    {
        { "Vertical run", [1, 1.1m, 1.2m, 1.3m, 1.5m, 1.7m, 2, 2.2m] },
        { "Uptrend", [1, 1.02m, 1.04m, 1.2m, 1.3m, 1.2m, 1.15m, 1.16m] },
        { "Breakdown", [2, 1.9m, 1.6m, 1.4m, 1.1m, 0.9m, 0.8m, 0.7m] },
        { "Bounce off the lows", [1, 3, 2.5m, 1, 0.8m, 0.9m, 1, 1.1m] },
        { "Distribution", [1, 1.8m, 1.7m, 1.6m, 1.4m, 1.2m, 1.1m, 1.02m] },
        { "Slow bleed", [2, 1.9m, 1.8m, 1.7m, 1.6m, 1.55m, 1.5m, 1.45m] },
        { "Basing", [1, 1.01m, 1, 0.99m, 1, 1.01m, 1, 1] },
    };

    [Theory, MemberData(nameof(Charts))]
    public void Names_the_shape_of_a_chart(string pattern, decimal[] closes) =>
        Assert.Equal(pattern, ChartReader.Read(Sample.Candles(closes))!.Pattern);

    [Fact]
    public void Seven_candles_are_not_a_shape() => Assert.Null(ChartReader.Read(Sample.Candles(1, 2, 3, 4, 5, 6, 7)));

    [Theory]
    [InlineData(1, 0, "only coin")]
    [InlineData(30, 0, "none of them graduated")]
    [InlineData(30, 3, "3 graduated and 1 still have money")]
    public void A_creators_past_in_one_sentence(int launched, int graduated, string expected)
    {
        var alive = new CreatedCoin("a", "A", null, null, true, 1, 1, 10_000);
        Assert.Contains(expected, CreatorRecord.From("w", launched, graduated, 5, "A", [alive, alive with { LiquidityUsd = 10 }]).Summary);
    }
}
