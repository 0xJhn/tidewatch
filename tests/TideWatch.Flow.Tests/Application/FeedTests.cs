using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using TideWatch.Flow.Application;
using TideWatch.Flow.Application.Feeds;
using TideWatch.Flow.Domain.Coins;
using TideWatch.Flow.Domain.Traders;
using TideWatch.Flow.Domain.Trades;
using TideWatch.Flow.Infrastructure;
using TideWatch.Flow.Infrastructure.Gmgn;
using TideWatch.Flow.Infrastructure.Storage;
using TideWatch.Flow.Tests.Domain;
using TideWatch.Flow.Tests.Fakes;
using static TideWatch.Flow.Tests.Fakes.Sample;

namespace TideWatch.Flow.Tests.Application;

public sealed class FeedTests : IDisposable
{
    private readonly FakeClock _clock = new();
    private readonly FlowDbContext _context = new(
        new DbContextOptionsBuilder<FlowDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
    private readonly TapeStore _tape;
    private readonly AlertStore _alerts;
    private readonly LiveBoards _boards;

    public FeedTests()
    {
        _tape = new TapeStore(_context);
        _alerts = new AlertStore(_context);
        _boards = new LiveBoards(_clock);
    }

    public void Dispose() => _context.Dispose();

    [Fact]
    public async Task The_tape_keeps_a_trade_once_and_remembers_the_trader()
    {
        var trade = Buy("ann");
        var feed = new TapeFeed(new FakeSource { Trades = [Watched(trade, "Ann")] }, _tape);
        Assert.Equal(1, await feed.RunAsync(default));
        Assert.Equal(0, await feed.RunAsync(default));

        // A later trade without a name doesn't wipe the name.
        await _tape.AddAsync([Watched(Buy("ann", minute: 5), null)], default);
        var trader = (await new TraderStore(_context).FindAsync("ann", default))!;
        Assert.Equal(("Ann", Noon.AddMinutes(5)), (trader.Name, trader.LastTradeAt));
    }

    [Fact]
    public async Task Old_trades_are_cleaned_up()
    {
        await _tape.AddAsync([Watched(Buy("a", minute: -60 * 49)), Watched(Buy("b"))], default);
        await new TapeCleanup(_tape, new FlowOptions(), _clock).RunAsync(default);
        Assert.Equal("b", Assert.Single(await _tape.GetTradesAsync(DateTimeOffset.MinValue, default)).Wallet);
    }

    [Fact]
    public async Task An_alert_is_raised_once_with_another_coin_to_compare_with()
    {
        await _tape.AddAsync([Watched(Buy("a", minute: -3)), Watched(Buy("b", minute: -2)), Watched(Buy("c", minute: -1, price: 2))], default);
        _boards.Replace(LiveBoards.Hour, [Coin("coin"), Coin("other")]);
        var feed = new AlertFeed(_tape, _alerts, TradeTests.Reader, _boards, new Random(1), _clock);

        Assert.Equal(1, await feed.RunAsync(default));
        Assert.Equal(0, await feed.RunAsync(default));

        var alert = Assert.Single(await _alerts.GetSinceAsync(DateTimeOffset.MinValue, default));
        Assert.Equal((FlowState.Cluster, 2m, Address("other")), (alert.State, alert.PriceUsd, alert.ControlAddress));
    }

    [Fact]
    public async Task Alerts_are_graded_when_their_time_has_come()
    {
        await _alerts.AddAsync([TradeTests.Alert(FlowState.Cluster)], default);
        _context.ChangeTracker.Clear();
        var candles = new FakeSource { Candles = { [Address("coin")] = Candles(1, 3, 1.5m), [Address("other")] = Candles(2, 1) } };
        var feed = new GradeFeed(_alerts, candles, _clock);
        Assert.Equal(0, await feed.RunAsync(default));

        _clock.Now = Noon.AddMinutes(16);
        Assert.Equal(1, await feed.RunAsync(default));
        _context.ChangeTracker.Clear();

        var alert = Assert.Single(await _alerts.GetSinceAsync(DateTimeOffset.MinValue, default));
        Assert.Equal(new TideWatch.Flow.Domain.Alerts.AlertOutcome(15, 50, 203, -50, true), Assert.Single(alert.Outcomes));
        Assert.Equal(Noon.AddHours(1), alert.NextGradeAt);
    }

    [Fact]
    public async Task Trader_figures_take_turns_even_when_GMGN_knows_nothing()
    {
        await _tape.AddAsync([Watched(Buy("a", minute: -2)), Watched(Buy("b", minute: -1))], default);
        var source = new FakeSource();
        var feed = new TraderStatsFeed(source, new TraderStore(_context), _clock);
        for (var i = 0; i < 3; i++)
        {
            await feed.RunAsync(default);
        }

        Assert.Equal(["b", "a"], source.Measured);
        _clock.Now = Noon.AddMinutes(31);
        await feed.RunAsync(default);
        Assert.Equal(3, source.Measured.Count);
    }

    [Fact]
    public async Task The_spotlight_skips_coins_nobody_can_sell()
    {
        await _tape.AddAsync([Watched(Buy("a", "bought", -1)), Watched(Buy("b", "bought", -1)), Watched(Buy("a", "lonely", -1))], default);
        _boards.Replace(LiveBoards.Hour, [GoodCoin("deep"), Coin("thin") with { LiquidityUsd = 500 }]);
        var spotlight = new FakeSpotlight();
        await new SpotlightFeed(_boards, _tape, spotlight, _clock).RunAsync(default);
        Assert.Equal([Address("deep"), Address("bought")], spotlight.Coins.Select(c => c.Address));
        Assert.Equal([false, null], spotlight.Coins.Select(c => c.IsWashTraded));
    }

    [Fact]
    public async Task A_refusal_is_noted_and_a_bug_is_not_hidden()
    {
        var log = new FeedLog();
        var runner = new FeedRunner(log, _clock, NullLogger<FeedRunner>.Instance);
        await runner.RunAsync("feed", new FakeFeed(() => 3), default);
        await runner.RunAsync("feed", new FakeFeed(() => throw new GmgnException(GmgnProblem.Paused, "wait")), default);
        Assert.Equal(new FeedRun("feed", Noon, 3, "wait"), Assert.Single(log.Runs));
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            runner.RunAsync("feed", new FakeFeed(() => throw new InvalidOperationException("secret detail")), default));
        Assert.DoesNotContain("secret", log.Runs[0].LastError);
    }

    [Fact]
    public void Recent_items_replace_older_copies_and_forget_the_oldest()
    {
        var items = new RecentItems<(string Id, int Minute, string Text)>(i => i.Id, i => Noon.AddMinutes(i.Minute), 2);
        items.Merge([("a", 1, "old"), ("b", 2, "b")]);
        items.Merge([("a", 1, "new")]);
        Assert.Equal(["b", "new"], items.Newest().Select(i => i.Text));
        items.Merge([("c", 3, "c")]);
        Assert.Equal(["c", "b"], items.Newest().Select(i => i.Text));
    }

    private static WatchedTrade Watched(Trade trade, string? name = null) =>
        new(trade, new TraderIdentity(trade.Wallet, trade.Kind, name, null, null));

    private sealed class FakeFeed(Func<int> run) : IFeed
    {
        public Task<int> RunAsync(CancellationToken cancellationToken) => Task.FromResult(run());
    }

    private sealed class FakeSpotlight : ISpotlight
    {
        public IReadOnlyList<SpottedCoin> Coins { get; private set; } = [];

        public Task PublishAsync(IReadOnlyList<SpottedCoin> coins, CancellationToken cancellationToken)
        {
            Coins = coins;
            return Task.CompletedTask;
        }
    }

    private sealed class FakeSource : ITradeSource, ICandleSource, ITraderStatsSource
    {
        public IReadOnlyList<WatchedTrade> Trades { get; init; } = [];
        public Dictionary<string, IReadOnlyList<Candle>> Candles { get; } = [];
        public List<string> Measured { get; } = [];

        public Task<IReadOnlyList<WatchedTrade>> GetLatestAsync(WalletKind kind, CancellationToken cancellationToken) => Task.FromResult(Trades);

        public Task<IReadOnlyList<Candle>> GetCandlesAsync(
            string address, CandleSize size, DateTimeOffset from, DateTimeOffset to, CancellationToken cancellationToken) =>
            Task.FromResult(Candles[address]);

        public Task<TraderStats?> GetStatsAsync(string wallet, CancellationToken cancellationToken)
        {
            Measured.Add(wallet);
            return Task.FromResult<TraderStats?>(null);
        }
    }
}
