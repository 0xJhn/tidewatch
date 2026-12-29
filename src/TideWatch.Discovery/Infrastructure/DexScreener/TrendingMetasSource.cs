using TideWatch.ServiceDefaults.Solana;
using TideWatch.Discovery.Application;
using TideWatch.Discovery.Domain;

namespace TideWatch.Discovery.Infrastructure.DexScreener;

/// <summary>Tokens in the themes that trend on DEX Screener. The theme's slug becomes the hint.</summary>
internal sealed class TrendingMetasSource(DexScreenerListsClient lists, ILogger<TrendingMetasSource> logger)
    : ITokenSource
{
    public string Name => "trending-metas";

    public async Task<IReadOnlyList<TokenCandidate>> FindAsync(CancellationToken cancellationToken)
    {
        var slugs = (await lists.GetTrendingMetasAsync(cancellationToken)).Select(m => m.Slug).OfType<string>();
        var candidates = new List<TokenCandidate>();
        Exception? failure = null;

        foreach (var slug in slugs)
        {
            try
            {
                candidates.AddRange((await lists.GetMetaPairsAsync(slug, cancellationToken))
                    .Where(p => p.ChainId == "solana" && Untrusted.IsSolanaAddress(p.BaseToken?.Address))
                    .Select(p => new TokenCandidate(p.BaseToken!.Address!, ThemeHint: slug)));
            }
            catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
            {
                logger.LogWarning(exception, "Skipped trending theme {Slug}", slug);
                failure = exception;
            }
        }

        // A token in several themes keeps the one that trends most, which comes first.
        return candidates.Count == 0 && failure is not null
            ? throw new HttpRequestException("None of the trending themes could be read.", failure)
            : [.. candidates.DistinctBy(c => c.Address)];
    }
}
