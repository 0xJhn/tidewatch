namespace TideWatch.Discovery.Domain;

/// <summary>What a token's main pool looked like at one moment.</summary>
public sealed class MarketSnapshot
{
    public required string TokenAddress { get; init; }
    public required DateTimeOffset TakenAt { get; init; }
    public string? PoolAddress { get; init; }
    public required decimal PriceUsd { get; init; }
    public decimal? LiquidityUsd { get; init; }
    public decimal? MarketCapUsd { get; init; }
    public decimal VolumeH1 { get; init; }
    public decimal VolumeH24 { get; init; }
    public int BuysH1 { get; init; }
    public int SellsH1 { get; init; }
    public decimal? PriceChangeH1 { get; init; }
    public decimal? PriceChangeH24 { get; init; }
    public DateTimeOffset? PairCreatedAt { get; init; }
}
