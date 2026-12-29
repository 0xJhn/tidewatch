using TideWatch.Flow.Application;
using TideWatch.Flow.Domain.Calls;
using TideWatch.Flow.Domain.Trades;
using TideWatch.Flow.Infrastructure.Gmgn;
using TideWatch.Flow.Tests.Fakes;

namespace TideWatch.Flow.Tests.Gmgn;

/// <summary>The JSON has GMGN's shape with made-up values.</summary>
public class AdapterTests
{
    private static readonly string Coin = Sample.Address("coin");
    private static readonly string Wallet = Sample.Address("wallet");
    private readonly FakeGmgn _gmgn = new();

    [Fact]
    public async Task Reads_a_trending_coin_with_numbers_as_text()
    {
        _gmgn.Answers["/v1/market/rank"] = $$"""
            {"data":{"rank":[
              {"address":"{{Coin}}","name":"Cat\u0000","symbol":"CAT","logo":"javascript:alert(1)","price":"0.5","market_cap":1000,"liquidity":"","volume":50,
               "price_change_percent5m":-1.5,"price_change_percent1h":"20","top_10_holder_rate":0.2,"bundler_rate":0.1,"is_wash_trading":true,"renounced_mint":1,
               "creator_token_status":"creator_close","open_timestamp":0,"creation_timestamp":1798545600,"twitter_username":"https://evil.example/x","cto_flag":"0"},
              {"address":"not an address","symbol":"BAD"},
              {"address":"So11111111111111111111111111111111111111112","symbol":"SOL"}]} }
            """;

        var coin = Assert.Single(await new GmgnBoards(_gmgn).GetTrendingAsync("1h", default));

        Assert.Equal(("Cat", "CAT", 0.5m, 1000m), (coin.Name, coin.Symbol, coin.PriceUsd, coin.MarketCapUsd));
        Assert.Equal((-1.5m, 20m, 0.2m, 0.1m), (coin.Change5m, coin.Change1h, coin.Top10Share, coin.BundledShare));
        Assert.Equal((true, true, true, false), (coin.IsWashTraded, coin.MintRevoked, coin.CreatorSoldOut, coin.IsCommunityTakeover));
        Assert.Equal(DateTimeOffset.FromUnixTimeSeconds(1798545600), coin.CreatedAt);
        // Missing stays unknown, and links that go elsewhere are dropped.
        Assert.Null(coin.LiquidityUsd);
        Assert.Null(coin.RugRisk);
        Assert.Null(coin.LogoUrl);
        Assert.Null(coin.XUrl);
        Assert.Contains("interval=1h", _gmgn.Requests[0].Uri.Query);
    }

    [Fact]
    public async Task Launches_come_in_three_stages()
    {
        _gmgn.Answers["/v1/trenches"] = $$"""
            {"new_creation":[{"address":"{{Sample.Address("a")}}","symbol":"A","usd_market_cap":5000,"created_timestamp":1798545600,"twitter":"someone/status/12"}],
             "near_completion":[{"address":"{{Sample.Address("b")}}","symbol":"B","progress":0.95}],
             "completed":[{"address":"{{Sample.Address("c")}}","symbol":"C","volume_24h":9,"created_timestamp":1798545600,"open_timestamp":1798549200}]}
            """;
        var boards = await new GmgnBoards(_gmgn).GetLaunchesAsync(default);
        Assert.Equal("https://x.com/someone/status/12", Assert.Single(boards.New).XUrl);
        Assert.True(Assert.Single(boards.Graduating).IsLaunching);
        Assert.Equal(9, Assert.Single(boards.Graduated).VolumeUsd);
        Assert.Equal(DateTimeOffset.FromUnixTimeSeconds(1798549200), boards.Graduated[0].CreatedAt);
        Assert.Equal(5000, Assert.Single(boards.Launches).MarketCapUsd);
    }

    [Fact]
    public async Task Trades_leave_out_volume_fakers_and_things_that_are_no_memecoin()
    {
        _gmgn.Answers["/v1/user/smartmoney"] = $$"""
            {"list":[
              {{Row("tx1", Coin, "\"smart_degen\"")}},
              {{Row("tx2", Coin, "\"kol\",\"smart_degen\"")}},
              {{Row("tx3", Coin, "\"wash_trader\"")}},
              {{Row("tx4", "Xs" + Sample.Address("stock")[2..], "")}},
              {{Row("tx5", Coin, "", side: "transfer")}},
              {{Row("tx6", Coin, "", usd: "0")}}]}
            """;

        var trades = await new GmgnTape(_gmgn).GetLatestAsync(WalletKind.Smart, default);

        Assert.Equal([WalletKind.Smart, WalletKind.Kol], trades.Select(t => t.Trade.Kind));
        var first = trades[0];
        Assert.Equal((TradeSide.Buy, 250m, 0.001m, 1_000_000m), (first.Trade.Side, first.Trade.AmountUsd, first.Trade.PriceUsd, first.Trade.MarketCapUsd!.Value));
        Assert.Equal(("Ann", "ann_x"), (first.Trader.Name, first.Trader.XHandle));
    }

    private static string Row(string hash, string coin, string tags, string side = "buy", string usd = "250") => $$"""
        {"transaction_hash":"{{hash}}","maker":"{{Wallet}}","side":"{{side}}","amount_usd":{{usd}},"price_usd":0.001,"timestamp":1798545600,"base_address":"{{coin}}",
         "base_token":{"symbol":"CAT","total_supply":"1000000000","launchpad":"pump"},
         "maker_info":{"twitter_name":"Ann","twitter_username":"ann_x","tags":[{{tags}}]} }
        """;

    [Fact]
    public async Task Calls_keep_the_peak_apart_from_the_result_so_far()
    {
        _gmgn.Answers["/v1/callout/global"] = $$"""
            {"list":[{"ulid":"1","call_wallet":"{{Wallet}}","call_token":"{{Coin}}","call_mc":"1000","create_time":1798545600000,"multiplier":"2.5","price_change":"-0.4",
              "display_name":"Ann","token_symbol":"CAT","is_kol":true,"current_holding_usd":0,"sold_amount":"5","call_thesis":{"source_content":"cats"} }]}
            """;
        var call = Assert.Single(await new GmgnCallouts(_gmgn).GetCallsAsync(default));
        Assert.Equal((2.5m, -40m, true, "cats"), (call.PeakMultiple, call.ChangeNow, call.HasSold, call.Text));
        Assert.Equal(DateTimeOffset.FromUnixTimeSeconds(1798545600), call.At);
    }

    [Fact]
    public async Task Signals_of_an_unknown_type_are_skipped()
    {
        _gmgn.Answers["/v1/market/token_signal"] = $$"""
            [{"id":"1","token_address":"{{Coin}}","signal_type":12,"trigger_at":1798545600,"trigger_mc":1,"signal_times":3,"data":{"symbol":"CAT"} },
             {"id":"2","token_address":"{{Coin}}","signal_type":99,"trigger_at":1798545600}]
            """;
        var signal = Assert.Single(await new GmgnSignals(_gmgn).GetSignalsAsync(default));
        Assert.Equal((SignalType.SmartMoneyBuy, "CAT", 3), (signal.Type, signal.Symbol, signal.Times));
        Assert.Contains("mc_min", _gmgn.Requests[0].Body);
    }

    [Fact]
    public async Task A_wallet_that_never_traded_has_no_figures()
    {
        var source = new GmgnTraderStats(_gmgn, new FakeClock());
        _gmgn.Answers["/v1/user/wallet_stats"] = """{"buy":0,"sell":0}""";
        Assert.Null(await source.GetStatsAsync(Wallet, default));

        _gmgn.Answers["/v1/user/wallet_stats"] = """
            {"buy":10,"sell":5,"realized_profit":"99.5","pnl_stat":{"winrate":0.6,"token_num":7,"pnl_lt_nd5_num":1,"pnl_2x_5x_num":2,"pnl_gt_5x_num":1,"avg_holding_period":90.7}}
            """;
        var stats = (await source.GetStatsAsync(Wallet, default))!;
        Assert.Equal((99.5m, 0.6m, 7, 3, 1, 90), (stats.ProfitUsd!.Value, stats.WinRate!.Value, stats.Coins, stats.BigWins, stats.BigLosses, stats.HoldSeconds!.Value));
    }

    [Fact]
    public async Task One_coin_combines_its_facts_and_its_security()
    {
        _gmgn.Answers["/v1/token/info"] = $$"""
            {"address":"{{Coin}}","symbol":"CAT","name":"Cat","circulating_supply":"1000","ath_price":"3","liquidity":"500","price":{"price":"2","price_1h":"1","volume_1h":"70"},
             "dev":{"creator_address":"{{Wallet}}","creator_token_status":"creator_hold"},"link":{"twitter_username":"cat"},"stat":{"top_10_holder_rate":"0.3"},"wallet_tags_stat":{"smart_wallets":4} }
            """;
        _gmgn.Answers["/v1/token/security"] = """{"renounced_mint":true,"renounced_freeze_account":false}""";
        var coin = (await new GmgnCoins(_gmgn).FindAsync(Coin, default))!;
        Assert.Equal((2000m, 3000m, 100m, 70m), (coin.MarketCapUsd, coin.HighestMarketCapUsd, coin.Change1h, coin.VolumeUsd));
        Assert.Equal((true, false, false, 4m, "https://x.com/cat"), (coin.MintRevoked, coin.FreezeRevoked, coin.CreatorSoldOut, coin.SmartWallets, coin.XUrl));
    }

    [Fact]
    public async Task An_unknown_coin_is_not_found()
    {
        _gmgn.Answers["/v1/token/info"] = """{"address":"","symbol":""}""";
        Assert.Null(await new GmgnCoins(_gmgn).FindAsync(Coin, default));
    }

    [Theory]
    [InlineData(WalletGroup.Smart, "token_top_holders", "tag=smart_degen")]
    [InlineData(WalletGroup.Kol, "token_top_holders", "tag=renowned")]
    [InlineData(WalletGroup.Winners, "token_top_traders", "order_by=profit")]
    [InlineData(WalletGroup.Holders, "token_top_holders", "order_by=amount_percentage")]
    public async Task Each_wallet_group_asks_its_own_question_and_skips_the_pool(WalletGroup group, string path, string query)
    {
        var body = $$"""{"list":[{"address":"{{Wallet}}","addr_type":0,"usd_value":"5","tags":null},{"address":"{{Coin}}","addr_type":2}]}""";
        _gmgn.Answers["/v1/market/" + path] = body;
        Assert.Equal(Wallet, Assert.Single(await new GmgnCoins(_gmgn).GetWalletsAsync(Coin, group, default)).Wallet);
        Assert.Contains(query, _gmgn.Requests[0].Uri.Query);
    }

    [Fact]
    public async Task Candles_and_the_creator_are_read()
    {
        _gmgn.Answers["/v1/market/token_kline"] = """{"list":[{"time":1798545660000,"open":"1","high":"2","low":"1","close":"2","volume":"5"},{"time":1798545600000,"open":"1","high":"1","low":"1","close":"1"},{"time":0}]}""";
        _gmgn.Answers["/v1/user/created_tokens"] = $$"""{"inner_count":3,"open_count":1,"creator_ath_info":{"ath_mc":"90000"},"tokens":[{"token_address":"{{Coin}}","symbol":"CAT","is_open":true,"pool_liquidity":"9000"}]}""";
        var source = new GmgnCoins(_gmgn);
        var candles = await source.GetCandlesAsync(Coin, CandleSize.OneMinute, Sample.Noon, Sample.Noon.AddHours(1), default);
        Assert.Equal([1m, 2m], candles.Select(c => c.Close));
        var record = await source.GetCreatorAsync(Wallet, default);
        Assert.Equal((4, 1, 1, 90_000m), (record.Launched, record.Graduated, record.StillAlive, record.BestMarketCapUsd!.Value));
    }
}
