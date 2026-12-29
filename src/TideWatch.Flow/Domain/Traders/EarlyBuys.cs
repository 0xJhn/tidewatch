using TideWatch.Flow.Domain.Trades;

namespace TideWatch.Flow.Domain.Traders;

/// <param name="Early">Coins this wallet bought before most of the others did.</param>
/// <param name="Shared">Coins it bought that at least two other watched wallets bought too.</param>
public sealed record EarlyRecord(int Early, int Shared);

/// <summary>
/// Finds out who gets in first. For every coin that at least three watched wallets bought, they are put in
/// the order of their first buy. The first third was early: they bought and others followed.
/// </summary>
public static class EarlyBuys
{
    private const int FewestBuyers = 3;

    public static IReadOnlyDictionary<string, EarlyRecord> Count(IEnumerable<Trade> trades) =>
        trades.Where(t => t.Side == TradeSide.Buy)
            .GroupBy(t => t.CoinAddress)
            .SelectMany(OrderOfArrival)
            .GroupBy(arrival => arrival.Wallet)
            .ToDictionary(w => w.Key, w => new EarlyRecord(w.Count(a => a.WasEarly), w.Count()));

    private static IEnumerable<(string Wallet, bool WasEarly)> OrderOfArrival(IEnumerable<Trade> buys)
    {
        var wallets = buys.GroupBy(t => t.Wallet).OrderBy(w => w.Min(t => t.At)).Select(w => w.Key).ToList();
        return wallets.Count < FewestBuyers
            ? []
            : wallets.Select((wallet, place) => (wallet, place < Math.Max(1, wallets.Count / 3)));
    }
}
