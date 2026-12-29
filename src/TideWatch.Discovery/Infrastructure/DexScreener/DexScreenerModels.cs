using System.Text.Json;

namespace TideWatch.Discovery.Infrastructure.DexScreener;

internal sealed record ProfileDto(string? ChainId, string? TokenAddress, string? Icon, string? Description);

internal sealed record MetaDto(string? Slug);

internal sealed record MetaDetailDto(JsonElement Pairs);

internal sealed record PairDto(
    string? ChainId,
    string? PairAddress,
    string? Url,
    BaseTokenDto? BaseToken,
    decimal? PriceUsd,
    WindowsDto<TradesDto>? Txns,
    WindowsDto<decimal?>? Volume,
    WindowsDto<decimal?>? PriceChange,
    LiquidityDto? Liquidity,
    decimal? MarketCap,
    decimal? PairCreatedAt,
    PairInfoDto? Info);

internal sealed record BaseTokenDto(string? Address, string? Name, string? Symbol);

/// <summary>A figure over the last hour and the last day.</summary>
internal sealed record WindowsDto<T>(T? H1, T? H24);

internal sealed record TradesDto(int? Buys, int? Sells);

internal sealed record LiquidityDto(decimal? Usd);

internal sealed record PairInfoDto(string? ImageUrl);
