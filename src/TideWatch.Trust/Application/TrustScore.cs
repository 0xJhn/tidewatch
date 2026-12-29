using TideWatch.Trust.Domain;

namespace TideWatch.Trust.Application;

public sealed record TrustScore(
    string TokenAddress,
    Suspicion Suspicion,
    decimal TrustedShare,
    IReadOnlyList<ScoreFlag> Flags,
    int? UniqueTradersH1,
    DateTimeOffset? DeepCheckedAt,
    DateTimeOffset ScoredAt)
{
    public static TrustScore From(TokenTrust token) => new(
        token.TokenAddress,
        token.Suspicion,
        SuspicionPolicy.TrustedShare(token.Suspicion),
        [.. token.Flags.Select(f => new ScoreFlag(f.Code, f.Label, f.Detail))],
        token.Traders?.UniqueTradersH1,
        new[] { token.Traders?.CheckedAt, token.Insiders?.CheckedAt }.Max(),
        token.ScoredAt);
}

public sealed record ScoreFlag(string Code, string Label, string Detail);
