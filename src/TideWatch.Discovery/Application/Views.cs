using TideWatch.Discovery.Domain;

namespace TideWatch.Discovery.Application;

public sealed record Page<T>(IReadOnlyList<T> Items, int Total);

public sealed record TokenView(
    string Address,
    string Name,
    string Symbol,
    string? Description,
    string? ImageUrl,
    string Url,
    string? ThemeHint,
    DateTimeOffset? PairCreatedAt,
    DateTimeOffset FirstSeenAt,
    DateTimeOffset LastSeenAt,
    SnapshotView? Latest)
{
    public static TokenView From(Token token, MarketSnapshot? latest) => new(
        token.Address, token.Name, token.Symbol, token.Description, token.ImageUrl, token.Url, token.ThemeHint,
        token.PairCreatedAt, token.FirstSeenAt, token.LastSeenAt, latest is null ? null : SnapshotView.From(latest));
}

public sealed record SnapshotView(
    string TokenAddress,
    string? PoolAddress,
    decimal PriceUsd,
    decimal? LiquidityUsd,
    decimal? MarketCapUsd,
    decimal VolumeH1,
    decimal VolumeH24,
    int BuysH1,
    int SellsH1,
    decimal? PriceChangeH1,
    decimal? PriceChangeH24,
    DateTimeOffset? PairCreatedAt,
    DateTimeOffset TakenAt)
{
    public static SnapshotView From(MarketSnapshot s) => new(
        s.TokenAddress, s.PoolAddress, s.PriceUsd, s.LiquidityUsd, s.MarketCapUsd, s.VolumeH1, s.VolumeH24,
        s.BuysH1, s.SellsH1, s.PriceChangeH1, s.PriceChangeH24, s.PairCreatedAt, s.TakenAt);
}

public sealed record DiscoveryStatusView(
    int TrackedTokens, DateTimeOffset? LastRefreshAt, string? LastError, IReadOnlyList<SourceStatus> Sources);

public sealed record SourceStatus(string Name, DateTimeOffset? LastRunAt, int LastFound, string? LastError);
