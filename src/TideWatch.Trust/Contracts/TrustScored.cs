using System.Text.Json.Serialization;
using TideWatch.Trust.Domain;
using Wolverine.Attributes;

namespace TideWatch.Trust.Contracts;

[MessageIdentity("tidewatch.trust-scored")]
public sealed record TrustScored(
    string TokenAddress,
    [property: JsonConverter(typeof(JsonStringEnumConverter<Suspicion>))] Suspicion Suspicion,
    decimal TrustedShare,
    IReadOnlyList<TrustFlag> Flags,
    DateTimeOffset ScoredAt);

public sealed record TrustFlag(string Code, string Label, string Detail);
