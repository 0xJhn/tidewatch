using System.ComponentModel;
using System.Text.Json;
using ModelContextProtocol.Server;

namespace TideWatch.Assistant;

/// <param name="Chart">The shape of the last hours in words. Null when there are too few candles.</param>
public sealed record CoinReport(JsonElement Coin, JsonElement? Chart);

public enum CoinList
{
    FiveMinutes,
    OneHour,
    SixHours,
    OneDay,
    MostSearched,
    NewLaunches,
    AlmostGraduated,
    Graduated
}

public enum WalletGroup
{
    Smart,
    Kol,
    Winners,
    Holders
}

[McpServerToolType]
public sealed class CoinTools(ITideWatchApi api)
{
    [McpServerTool(Name = "list_coins", ReadOnly = true)]
    [Description("Coins that are trending on GMGN, searched most, or just launched, each with safety checks, theme and smart-money flow.")]
    public async Task<IReadOnlyList<JsonElement>> List(
        [Description("Which list")] CoinList list = CoinList.OneHour,
        [Description("How many coins, up to 50")] int take = 15, CancellationToken cancellationToken = default)
    {
        var board = await api.RequireAsync(PathOf(list), "No coins yet.", cancellationToken);
        return board.GetProperty("coins").First(take);
    }

    [McpServerTool(Name = "check_coin", ReadOnly = true)]
    [Description("Everything about one Solana coin: market data, each safety check with its reason, watched wallets' trades, alerts and the chart in words. Works for any address.")]
    public async Task<CoinReport> Check(
        [Description("Coin address")] string address, CancellationToken cancellationToken)
    {
        var path = $"/api/coins/{Uri.EscapeDataString(address)}";
        var coin = await api.RequireAsync(path, "GMGN doesn't know that coin.", cancellationToken);
        var chart = await api.GetAsync($"{path}/chart?size=FiveMinutes", cancellationToken);
        return new(coin, chart?.GetProperty("reading"));
    }

    [McpServerTool(Name = "get_coin_wallets", ReadOnly = true)]
    [Description("Who is in a coin: smart money, KOLs, its most profitable traders (Winners) or its biggest holders, with what they bought, sold and still hold.")]
    public async Task<IReadOnlyList<JsonElement>> GetWallets(
        [Description("Coin address")] string address, [Description("Which wallets")] WalletGroup group = WalletGroup.Smart,
        CancellationToken cancellationToken = default) =>
        (await api.RequireAsync(
            $"/api/coins/{Uri.EscapeDataString(address)}/wallets?group={group}", "GMGN doesn't know that coin.", cancellationToken))
        .First(20);

    [McpServerTool(Name = "get_creator", ReadOnly = true)]
    [Description("The track record of the wallet that launched a coin: what else it launched and how that went.")]
    public Task<JsonElement> GetCreator(
        [Description("Creator wallet, from check_coin")] string wallet, CancellationToken cancellationToken) =>
        api.RequireAsync($"/api/creators/{Uri.EscapeDataString(wallet)}", "Nothing known about that wallet.", cancellationToken);

    private static string PathOf(CoinList list) => list switch
    {
        CoinList.FiveMinutes => "/api/coins?list=5m",
        CoinList.SixHours => "/api/coins?list=6h",
        CoinList.OneDay => "/api/coins?list=24h",
        CoinList.MostSearched => "/api/coins?list=searched",
        CoinList.NewLaunches => "/api/launches?stage=new",
        CoinList.AlmostGraduated => "/api/launches?stage=graduating",
        CoinList.Graduated => "/api/launches?stage=graduated",
        _ => "/api/coins?list=1h"
    };
}
