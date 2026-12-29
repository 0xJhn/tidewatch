using TideWatch.Flow.Application;
using TideWatch.Flow.Domain.Coins;
using TideWatch.ServiceDefaults.Solana;

namespace TideWatch.Flow.Infrastructure.Gmgn;

public sealed class GmgnCoins(IGmgnConnection gmgn) : ICoinSource, ICandleSource
{
    public async Task<Coin?> FindAsync(string address, CancellationToken cancellationToken)
    {
        var info = await gmgn.SendAsync<GmgnTokenInfo>(About("/v1/token/info", 2, address), cancellationToken);
        var security = await gmgn.SendAsync<GmgnSecurity>(About("/v1/token/security", 2, address), cancellationToken);
        return GmgnCoinMapper.ToCoin(info, security);
    }

    public async Task<IReadOnlyList<CoinWallet>> GetWalletsAsync(
        string address, WalletGroup group, CancellationToken cancellationToken)
    {
        var (path, tag, order) = group switch
        {
            WalletGroup.Smart => ("/v1/market/token_top_holders", "smart_degen", "buy_volume_cur"),
            WalletGroup.Kol => ("/v1/market/token_top_holders", "renowned", "buy_volume_cur"),
            WalletGroup.Winners => ("/v1/market/token_top_traders", null, "profit"),
            _ => ("/v1/market/token_top_holders", null, "amount_percentage"),
        };
        var request = About(path, 5, address,
            [("limit", "50"), ("order_by", order), ("direction", "desc"), .. tag is null ? Array.Empty<(string, string)>() : [("tag", tag)]]);
        var answer = await gmgn.SendAsync<GmgnWallets>(request, cancellationToken);
        return [.. (answer.List ?? []).Select(ToWallet).OfType<CoinWallet>()];
    }

    public async Task<CreatorRecord> GetCreatorAsync(string wallet, CancellationToken cancellationToken)
    {
        var answer = await gmgn.SendAsync<GmgnCreated>(
            GmgnRequest.Get("/v1/user/created_tokens", 2, ("chain", "sol"), ("wallet_address", wallet)), cancellationToken);
        var coins = (answer.Tokens ?? []).Where(c => Untrusted.IsSolanaAddress(c.TokenAddress)).Select(c => new CreatedCoin(
            c.TokenAddress!, c.Symbol ?? "?", GmgnValues.Link(c.Logo), GmgnValues.Time(c.CreateTimestamp), c.IsOpen == true,
            c.MarketCap, c.TokenAthMc, c.PoolLiquidity)).ToList();
        var graduated = GmgnValues.Count(answer.OpenCount);
        return CreatorRecord.From(wallet, Math.Max(graduated + GmgnValues.Count(answer.InnerCount), coins.Count), graduated,
            answer.CreatorAthInfo?.AthMc, answer.CreatorAthInfo?.TokenSymbol, coins);
    }

    public async Task<IReadOnlyList<Candle>> GetCandlesAsync(
        string address, CandleSize size, DateTimeOffset from, DateTimeOffset to, CancellationToken cancellationToken)
    {
        var answer = await gmgn.SendAsync<GmgnCandles>(
            About("/v1/market/token_kline", 3, address,
                ("resolution", NameOf(size)),
                ("from", from.ToUnixTimeMilliseconds().ToString()),
                ("to", to.ToUnixTimeMilliseconds().ToString())),
            cancellationToken);
        return [.. (answer.List ?? []).Select(ToCandle).OfType<Candle>().OrderBy(c => c.At)];
    }

    private static GmgnRequest About(string path, int weight, string address, params (string, string)[] query) =>
        GmgnRequest.Get(path, weight, [("chain", "sol"), ("address", address), .. query]);

    private static Candle? ToCandle(GmgnCandle row) =>
        GmgnValues.Time(row.Time) is { } at && row is { Open: { } open, High: { } high, Low: { } low, Close: { } close }
            ? new(at, open, high, low, close, row.Volume ?? 0)
            : null;

    private static CoinWallet? ToWallet(GmgnWallet row) =>
        // Type 2 is the coin's own pool, not a person.
        !Untrusted.IsSolanaAddress(row.Address) || row.AddrType == 2
            ? null
            : new(row.Address!, row.Name, GmgnValues.XHandle(row.TwitterUsername), GmgnValues.Link(row.Avatar),
                [.. (row.MakerTokenTags ?? []).Concat(row.Tags ?? []).OfType<string>().Distinct()],
                row.BuyVolumeCur ?? 0, row.SellVolumeCur ?? 0, row.UsdValue, row.AmountPercentage, row.SellAmountPercentage,
                row.Profit, row.ProfitChange, GmgnValues.Time(row.StartHoldingAt), GmgnValues.Time(row.LastActiveTimestamp));

    private static string NameOf(CandleSize size) => size switch
    {
        CandleSize.OneMinute => "1m",
        CandleSize.FiveMinutes => "5m",
        CandleSize.FifteenMinutes => "15m",
        CandleSize.OneHour => "1h",
        _ => "4h",
    };
}
