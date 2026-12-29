using TideWatch.Trust.Contracts;
using TideWatch.Trust.Domain;

namespace TideWatch.Trust.Application;

/// <summary>Takes in new evidence, scores the tokens it is about and announces the scores that are news.</summary>
public sealed class TrustScoring(ITrustStore store, TrustAssessor assessor, RescoreRules rules, TimeProvider clock)
{
    /// <summary>The cheap check: every token in a snapshot, no network.</summary>
    public async Task RecordMarketAsync(
        IReadOnlyDictionary<string, MarketActivity> activity, CancellationToken cancellationToken)
    {
        var known = await store.FindAsync([.. activity.Keys], cancellationToken);
        var updated = new List<TokenTrust>();
        foreach (var (address, market) in activity)
        {
            if (!known.TryGetValue(address, out var token))
            {
                token = new TokenTrust(address);
                store.Add(token);
            }

            if (token.TryUpdateMarket(market))
            {
                updated.Add(token);
            }
        }

        await RescoreAsync(updated, cancellationToken);
    }

    /// <summary>The deep check: what a detailed source found, by token address.</summary>
    public async Task RecordEvidenceAsync(
        IReadOnlyDictionary<string, IDeepEvidence> findings, CancellationToken cancellationToken)
    {
        var tokens = await store.FindAsync([.. findings.Keys], cancellationToken);
        foreach (var (address, token) in tokens)
        {
            findings[address].AttachTo(token);
        }

        await RescoreAsync(tokens.Values, cancellationToken);
    }

    private async Task RescoreAsync(IEnumerable<TokenTrust> tokens, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var news = tokens.Where(t => t.Rescore(assessor, rules, now)).Select(ToEvent).ToList();
        await store.SaveAndPublishAsync(news, cancellationToken);
    }

    private static TrustScored ToEvent(TokenTrust token) => new(
        token.TokenAddress,
        token.Suspicion,
        SuspicionPolicy.TrustedShare(token.Suspicion),
        [.. token.Flags.Select(f => new TrustFlag(f.Code, f.Label, f.Detail))],
        token.ScoredAt);
}
