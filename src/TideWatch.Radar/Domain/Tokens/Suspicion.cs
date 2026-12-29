using System.Text.Json.Serialization;

namespace TideWatch.Radar.Domain.Tokens;

[JsonConverter(typeof(JsonStringEnumConverter<Suspicion>))]
public enum Suspicion
{
    Low,
    Medium,
    High,
}

public sealed record TrustFlag(string Code, string Label, string Detail);
