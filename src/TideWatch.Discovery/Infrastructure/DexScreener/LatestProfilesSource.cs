using TideWatch.ServiceDefaults.Solana;
using TideWatch.Discovery.Application;
using TideWatch.Discovery.Domain;

namespace TideWatch.Discovery.Infrastructure.DexScreener;

/// <summary>Tokens whose team just filled in a DEX Screener profile, usually brand new.</summary>
internal sealed class LatestProfilesSource(DexScreenerListsClient lists) : ITokenSource
{
    public string Name => "latest-profiles";

    public async Task<IReadOnlyList<TokenCandidate>> FindAsync(CancellationToken cancellationToken) =>
        [.. (await lists.GetLatestProfilesAsync(cancellationToken))
            .Where(p => p.ChainId == "solana" && Untrusted.IsSolanaAddress(p.TokenAddress))
            .Select(p => new TokenCandidate(
                p.TokenAddress!, Untrusted.Text(p.Description), Untrusted.Link(p.Icon)))
            .DistinctBy(c => c.Address)];
}
