namespace TideWatch.Flow.Domain.Coins;

public sealed record CreatedCoin(
    string Address, string Symbol, string? LogoUrl, DateTimeOffset? CreatedAt, bool Graduated,
    decimal? MarketCapUsd, decimal? HighestMarketCapUsd, decimal? LiquidityUsd);

/// <summary>What became of everything this creator launched before.</summary>
public sealed record CreatorRecord(
    string Wallet, int Launched, int Graduated, decimal? BestMarketCapUsd, string? BestSymbol,
    int StillAlive, int Looked, string Summary, IReadOnlyList<CreatedCoin> Coins)
{
    private const decimal AliveLiquidity = 4_000;

    public static CreatorRecord From(
        string wallet, int launched, int graduated, decimal? best, string? bestSymbol, IReadOnlyList<CreatedCoin> coins)
    {
        var alive = coins.Count(c => c.Graduated && c.LiquidityUsd >= AliveLiquidity);
        return new(wallet, launched, graduated, best, bestSymbol, alive, coins.Count, Describe(launched, graduated, best, alive),
            [.. coins.OrderByDescending(c => c.HighestMarketCapUsd ?? 0)]);
    }

    private static string Describe(int launched, int graduated, decimal? best, int alive) => (launched, graduated) switch
    {
        (0, _) => "GMGN shows no launches for this wallet.",
        (1, _) => "This is the only coin this wallet launched, so there is no track record to judge.",
        (_, 0) => $"Launched {launched:N0} coins and none of them graduated.",
        _ => $"Launched {launched:N0} coins: {graduated:N0} graduated and {alive:N0} still have money in the pool. Best peak ${best ?? 0:N0}.",
    };
}
