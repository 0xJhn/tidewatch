using TideWatch.Flow.Application;
using TideWatch.Flow.Domain.Traders;
using TideWatch.Flow.Domain.Trades;
using TideWatch.ServiceDefaults.Solana;

namespace TideWatch.Flow.Infrastructure.Gmgn;

public sealed class GmgnTape(IGmgnConnection gmgn) : ITradeSource
{
    /// <summary>GMGN's own label for wallets that trade with themselves. Their buys mean nothing.</summary>
    private const string FakesVolume = "wash_trader";

    public async Task<IReadOnlyList<WatchedTrade>> GetLatestAsync(WalletKind kind, CancellationToken cancellationToken)
    {
        var (path, cost) = kind == WalletKind.Smart ? ("/v1/user/smartmoney", 2) : ("/v1/user/kol", 1);
        var answer = await gmgn.SendAsync<GmgnTrades>(
            GmgnRequest.Get(path, cost, ("chain", "sol"), ("limit", "100")), cancellationToken);
        return [.. (answer.List ?? []).Select(ToTrade).OfType<WatchedTrade>().DistinctBy(t => t.Trade.Id)];
    }

    private static WatchedTrade? ToTrade(GmgnTradeRow row)
    {
        var tags = row.MakerInfo?.Tags ?? [];
        if (!Untrusted.IsSolanaAddress(row.Maker) || !Untrusted.IsSolanaAddress(row.BaseAddress)
            || row.TransactionHash is null || GmgnValues.Time(row.Timestamp) is not { } at
            || row.AmountUsd is not > 0 || row.PriceUsd is not > 0
            || row.Side is not ("buy" or "sell") || tags.Contains(FakesVolume)
            || !Memecoins.IsOne(row.BaseAddress!, row.BaseToken?.Launchpad, row.BaseToken?.TotalSupply))
        {
            return null;
        }

        // The label decides, not the list: some wallets are on both.
        var kind = tags.Contains("kol") ? WalletKind.Kol : WalletKind.Smart;
        var maker = row.MakerInfo;
        return new(
            new Trade(
                $"{row.TransactionHash}:{row.Maker}:{row.BaseAddress}:{row.Side}", at, row.Maker!, kind,
                row.Side == "buy" ? TradeSide.Buy : TradeSide.Sell, row.BaseAddress!, row.BaseToken?.Symbol ?? "?",
                GmgnValues.Link(row.BaseToken?.Logo), row.AmountUsd.Value, row.PriceUsd.Value, MarketCap(row)),
            new TraderIdentity(
                row.Maker!, kind, maker?.TwitterName ?? maker?.Name, GmgnValues.XHandle(maker?.TwitterUsername), GmgnValues.Link(maker?.Avatar)));
    }

    private static decimal? MarketCap(GmgnTradeRow row)
    {
        // Doubles can't overflow here, and nobody needs a market cap to the cent.
        var value = (double)row.PriceUsd!.Value * (double)(row.BaseToken?.TotalSupply ?? 0);
        return value is > 0 and < 1e15 ? (decimal)value : null;
    }
}
