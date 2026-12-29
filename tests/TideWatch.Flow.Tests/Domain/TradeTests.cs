using TideWatch.Flow.Domain.Alerts;
using TideWatch.Flow.Domain.Traders;
using TideWatch.Flow.Domain.Trades;
using TideWatch.Flow.Tests.Fakes;
using static TideWatch.Flow.Tests.Fakes.Sample;

namespace TideWatch.Flow.Tests.Domain;

public class TradeTests
{
    internal static readonly FlowReader Reader = new([new ExitRule(), new SplitRule(), new HypeRule(), new ClusterRule()]);

    [Fact]
    public void A_wallet_counts_once_and_on_the_side_of_its_latest_trade()
    {
        var flow = Assert.Single(CoinFlow.From([Buy("a", minute: 1), Buy("a", minute: 2), Buy("b", minute: 1), Sell("b", minute: 3, usd: 40)]));
        Assert.Equal((1, 1), (flow.Buyers, flow.Sellers));
        Assert.Equal((300, 40, 260), (flow.BoughtUsd, flow.SoldUsd, flow.NetUsd));
        Assert.Equal(Noon.AddMinutes(3), flow.LastTradeAt);
    }

    [Fact]
    public void Bots_that_go_in_and_out_are_left_out()
    {
        Trade[] bot = [.. Enumerable.Range(0, 3).SelectMany(i => new[] { Buy("bot", minute: i), Sell("bot", minute: i) })];
        Assert.Empty(CoinFlow.From(bot));
        Assert.Equal(1, Assert.Single(CoinFlow.From([.. bot, Buy("human")])).Buyers);
    }

    [Fact]
    public void The_average_price_is_weighted_by_money()
    {
        var flow = Assert.Single(CoinFlow.From([Buy("a", price: 1, usd: 100), Buy("b", price: 3, usd: 300)]));
        Assert.Equal(2, flow.AverageBuyPrice);
    }

    [Theory]
    //          smart buy, KOL buy, smart sell, KOL sell
    [InlineData(2, 1, 0, 0, FlowState.Cluster)]
    [InlineData(1, 1, 0, 0, FlowState.Mixed)] // two wallets are a coincidence
    [InlineData(2, 1, 2, 0, FlowState.Mixed)] // too many leave at the same time
    [InlineData(0, 3, 0, 0, FlowState.Hype)]
    [InlineData(0, 2, 2, 0, FlowState.Split)]
    [InlineData(0, 1, 2, 1, FlowState.Exit)]
    [InlineData(1, 0, 1, 1, FlowState.Mixed)]
    public void Recognises_the_situation(int smartBuyers, int kolBuyers, int smartSellers, int kolSellers, FlowState state)
    {
        Trade[] trades =
        [
            .. Enumerable.Range(0, smartBuyers).Select(i => Buy($"sb{i}")),
            .. Enumerable.Range(0, kolBuyers).Select(i => Buy($"kb{i}", kind: WalletKind.Kol)),
            .. Enumerable.Range(0, smartSellers).Select(i => Sell($"ss{i}")),
            .. Enumerable.Range(0, kolSellers).Select(i => Sell($"ks{i}", kind: WalletKind.Kol)),
        ];
        Assert.Equal(state, Reader.Read(Assert.Single(CoinFlow.From(trades))).State);
    }

    [Theory]
    [InlineData("So11111111111111111111111111111111111111112", null, 1e9, false)]
    [InlineData("XsStock", null, 1e9, false)]
    [InlineData("Share", null, 5e3, false)]
    [InlineData("Share", "pump", 5e3, true)]
    [InlineData("Meme", null, 1e9, true)]
    [InlineData("Meme", null, null, true)]
    public void Only_memecoins_are_watched(string address, string? launchpad, double? supply, bool expected) =>
        Assert.Equal(expected, Memecoins.IsOne(address, launchpad, (decimal?)supply));

    [Fact]
    public void A_situation_is_news_once()
    {
        var reading = Reader.Read(CoinFlow.From([Buy("a"), Buy("b"), Buy("c")])[0]);
        Assert.Single(AlertPolicy.SelectNews([reading], []));
        Assert.Empty(AlertPolicy.SelectNews([reading], [Alert(FlowState.Cluster)]));
        Assert.Single(AlertPolicy.SelectNews([reading], [Alert(FlowState.Exit, 5), Alert(FlowState.Cluster)]));
        Assert.Empty(AlertPolicy.SelectNews([reading with { State = FlowState.Mixed }], []));
    }

    [Theory]
    [InlineData(FlowState.Cluster, 5, true)]
    [InlineData(FlowState.Cluster, -5, false)]
    [InlineData(FlowState.Exit, -5, true)]
    [InlineData(FlowState.Hype, 5, false)]
    public void Warnings_are_right_when_the_price_falls(FlowState state, int change, bool right)
    {
        var alert = Alert(state);
        alert.Grade(change, 10, 1);
        Assert.Equal(right, alert.Outcomes[0].WasRight);
    }

    [Fact]
    public void An_alert_is_graded_three_times_and_then_rests()
    {
        var alert = Alert(FlowState.Cluster);
        Assert.Equal(Noon.AddMinutes(15), alert.NextGradeAt);
        alert.Grade(1, 1, 1);
        Assert.Equal(Noon.AddHours(1), alert.NextGradeAt);
        alert.Grade(null, null, null);
        Assert.Null(alert.Outcomes[1].WasRight);
        alert.Grade(1, 1, 1);
        Assert.Null(alert.NextGradeAt);
        Assert.Equal([15, 60, 360], alert.Outcomes.Select(o => o.HorizonMinutes));
    }

    [Fact]
    public void The_scorecard_puts_the_control_next_to_the_result()
    {
        FlowAlert[] alerts = [Alert(FlowState.Cluster), Alert(FlowState.Cluster), Alert(FlowState.Cluster)];
        alerts[0].Grade(10, 30, 2);
        alerts[1].Grade(-4, 1, 4);
        alerts[2].Grade(null, null, null);
        Assert.Equal(new ScoreLine(FlowState.Cluster, 15, 2, 0.5m, 3, 15.5m, 3), Assert.Single(Scorecard.From(alerts)));
    }

    [Fact]
    public void Early_means_that_others_followed()
    {
        var early = EarlyBuys.Count(
        [
            Buy("first", minute: 0), Buy("second", minute: 5), Buy("third", minute: 9), Buy("third", minute: 1, coin: "alone"), Sell("seller"),
        ]);
        Assert.Equal(new EarlyRecord(1, 1), early["first"]);
        Assert.Equal(new EarlyRecord(0, 1), early["third"]);
        Assert.False(early.ContainsKey("seller"));
    }

    [Fact]
    public void Judges_a_trader_only_on_what_is_known()
    {
        var inspector = new TraderInspector([new RecordCheck(), new EdgeCheck(), new PaceCheck(), new LossCheck()]);
        Assert.Empty(inspector.Inspect(null));

        var fast = new TraderStats(5_000, 0.5m, 0.6m, 100, 5, 30, 10, 10, 20, Noon);
        Assert.Equal(["Pass", "Pass", "Fail", "Fail"], inspector.Inspect(fast).Select(c => c.Level.ToString()));
        Assert.Equal(3, inspector.Inspect(fast with { HoldSeconds = null }).Count);
    }

    internal static FlowAlert Alert(FlowState state, int minute = 0, string coin = "coin") =>
        new(Guid.NewGuid(), Noon.AddMinutes(minute), Address(coin), "COIN", null, state, "because", 1, 50_000, Address("other"));
}
