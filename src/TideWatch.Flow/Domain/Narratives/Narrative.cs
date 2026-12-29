using TideWatch.Flow.Domain.Coins;
using TideWatch.Flow.Domain.Trades;

namespace TideWatch.Flow.Domain.Narratives;

public enum NarrativeMood
{
    MoneyIn,
    MoneyOut,
    Quiet,
}

public sealed record NarrativeCoin(string Address, string Symbol, string? LogoUrl, int Buyers, int Sellers, decimal NetUsd, decimal? Change1h);

/// <summary>Where the watched wallets put their money in the last hour, by theme.</summary>
public sealed record Narrative(
    string Slug, string Name, string? Icon, NarrativeMood Mood, string Summary,
    int Buyers, int Sellers, decimal NetUsd, decimal NetUsdBefore, decimal VolumeUsd, int Coins, IReadOnlyList<NarrativeCoin> TopCoins);

public static class Narratives
{
    private const int CoinsShown = 5;
    private static readonly TimeSpan Window = TimeSpan.FromHours(1);

    /// <param name="trades">At least the last two hours, so this hour can be compared with the one before.</param>
    /// <param name="trending">The coins that trade most this hour.</param>
    public static IReadOnlyList<Narrative> Rank(
        IReadOnlyCollection<Trade> trades, IReadOnlyCollection<Coin> trending,
        IReadOnlyDictionary<string, ThemeLabel> labels, DateTimeOffset now)
    {
        var current = trades.Where(t => t.At > now - Window).ToLookup(t => SlugOf(t.CoinAddress));
        var before = trades.Where(t => t.At <= now - Window && t.At > now - 2 * Window).ToLookup(t => SlugOf(t.CoinAddress));
        var busy = trending.Where(c => c.IsWashTraded != true).ToLookup(c => SlugOf(c.Address));
        var changes = trending.DistinctBy(c => c.Address).ToDictionary(c => c.Address, c => c.Change1h);

        return
        [
            .. labels.Values.Where(l => l.Slug != ThemeLabel.Unsorted).DistinctBy(l => l.Slug)
                .Where(l => current.Contains(l.Slug) || busy.Contains(l.Slug))
                .Select(l => Describe(l, [.. current[l.Slug]], Net(before[l.Slug]), [.. busy[l.Slug]], changes))
                .OrderByDescending(n => n.Buyers - n.Sellers).ThenByDescending(n => n.NetUsd).ThenByDescending(n => n.VolumeUsd),
        ];

        string SlugOf(string address) => labels.TryGetValue(address, out var label) ? label.Slug : ThemeLabel.Unsorted;
    }

    private static Narrative Describe(
        ThemeLabel theme, List<Trade> trades, decimal netBefore, List<Coin> busy, Dictionary<string, decimal?> changes)
    {
        var stands = trades.GroupBy(t => t.Wallet).Select(w => w.MaxBy(t => t.At)!.Side).ToList();
        var (buyers, sellers) = (stands.Count(s => s == TradeSide.Buy), stands.Count(s => s == TradeSide.Sell));
        var net = Net(trades);
        var mood = buyers >= 2 && buyers > sellers && net > 0 ? NarrativeMood.MoneyIn
            : sellers >= 2 && sellers > buyers && net < 0 ? NarrativeMood.MoneyOut
            : NarrativeMood.Quiet;
        var flows = CoinFlow.From(trades).OrderByDescending(f => f.Buyers - f.Sellers).ThenByDescending(f => f.NetUsd).ToList();
        var coins = flows
            .Select(f => new NarrativeCoin(f.Address, f.Symbol, f.LogoUrl, f.Buyers, f.Sellers, f.NetUsd, changes.GetValueOrDefault(f.Address)))
            .Concat(busy.OrderByDescending(c => c.VolumeUsd)
                .Select(c => new NarrativeCoin(c.Address, c.Symbol, c.LogoUrl, 0, 0, 0, c.Change1h)))
            .DistinctBy(c => c.Address).ToList();

        return new(theme.Slug, theme.Name, theme.Icon, mood, Explain(mood, buyers, sellers, net, netBefore, busy.Count),
            buyers, sellers, net, netBefore, busy.Sum(c => c.VolumeUsd ?? 0), coins.Count, [.. coins.Take(CoinsShown)]);
    }

    private static string Explain(NarrativeMood mood, int buyers, int sellers, decimal net, decimal before, int busy)
    {
        var wallets = $"{buyers} watched {(buyers == 1 ? "wallet" : "wallets")} buying, {sellers} selling";
        var trend = net > before ? "more than the hour before" : "less than the hour before";
        return mood switch
        {
            NarrativeMood.MoneyIn => $"{wallets}. ${net:N0} net in, {trend}.",
            NarrativeMood.MoneyOut => $"{wallets}. ${-net:N0} net out.",
            _ when buyers + sellers == 0 => $"No watched wallets yet. {busy} {(busy == 1 ? "coin is" : "coins are")} trending.",
            _ => $"{wallets}. No clear direction.",
        };
    }

    private static decimal Net(IEnumerable<Trade> trades) =>
        trades.Sum(t => t.Side == TradeSide.Buy ? t.AmountUsd : -t.AmountUsd);
}
