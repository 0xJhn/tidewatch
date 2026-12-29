using TideWatch.Radar.Domain.Tokens;
using Wolverine.Attributes;

namespace TideWatch.Radar.Contracts;

[MessageIdentity("tidewatch.trust-scored")]
public sealed record TrustScored(
    string TokenAddress,
    Suspicion Suspicion,
    double TrustedShare,
    IReadOnlyList<TrustFlag> Flags,
    DateTimeOffset ScoredAt);
