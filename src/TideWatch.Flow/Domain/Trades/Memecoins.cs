using TideWatch.ServiceDefaults.Solana;

namespace TideWatch.Flow.Domain.Trades;

/// <summary>Leaves out what traders pay with and tokenised shares: they move for other reasons than a story.</summary>
public static class Memecoins
{
    /// <summary>Memecoins print hundreds of millions. Wrapped shares and metals exist in small numbers.</summary>
    private const decimal SmallSupply = 10_000_000;

    public static bool IsOne(string address, string? launchpad, decimal? supply) =>
        !MoneyTokens.Contains(address)
        && !address.StartsWith("Xs", StringComparison.Ordinal) // xStocks
        && (!string.IsNullOrEmpty(launchpad) || supply is null or >= SmallSupply);
}
