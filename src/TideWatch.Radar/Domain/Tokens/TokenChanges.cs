namespace TideWatch.Radar.Domain.Tokens;

/// <summary>One piece of news about one token. A new kind of news is a new implementation.</summary>
public interface ITokenChange
{
    string Address { get; }
    void ApplyTo(TrackedToken token);
}

public sealed record ProfileChange(
    string Address,
    string Name,
    string Symbol,
    string? ImageUrl,
    string Url,
    DateTimeOffset? PairCreatedAt,
    DateTimeOffset At) : ITokenChange
{
    public void ApplyTo(TrackedToken token) => token.Apply(this);
}

public sealed record MarketChange(
    string Address,
    double PriceUsd,
    double? LiquidityUsd,
    double? MarketCapUsd,
    double VolumeH1,
    double VolumeH24,
    double? PriceChangeH1,
    double? PriceChangeH24,
    DateTimeOffset? PairCreatedAt,
    DateTimeOffset At) : ITokenChange
{
    public void ApplyTo(TrackedToken token) => token.Apply(this);
}

public sealed record ThemeChange(
    string Address, string Slug, string Name, string? Icon, DateTimeOffset At) : ITokenChange
{
    public void ApplyTo(TrackedToken token) => token.Apply(this);
}

public sealed record TrustChange(
    string Address, Suspicion Suspicion, double TrustedShare, IReadOnlyList<TrustFlag> Flags, DateTimeOffset At)
    : ITokenChange
{
    public void ApplyTo(TrackedToken token) => token.Apply(this);
}
