using System.Text.Json.Serialization;

namespace TideWatch.Flow.Infrastructure.Gmgn;

/// <summary>A coin as it appears in every GMGN list. Lists name some fields differently, so both names are here.</summary>
public sealed record GmgnCoinRow
{
    public string? Address { get; init; }
    public string? Name { get; init; }
    public string? Symbol { get; init; }
    public string? Logo { get; init; }
    public decimal? Price { get; init; }
    public decimal? MarketCap { get; init; }
    public decimal? UsdMarketCap { get; init; }
    public decimal? HistoryHighestMarketCap { get; init; }
    public decimal? Liquidity { get; init; }
    public decimal? Volume { get; init; }
    [JsonPropertyName("volume_24h")] public decimal? DayVolume { get; init; }
    public decimal? Buys { get; init; }
    public decimal? Sells { get; init; }
    [JsonPropertyName("buys_24h")] public decimal? DayBuys { get; init; }
    [JsonPropertyName("sells_24h")] public decimal? DaySells { get; init; }
    [JsonPropertyName("price_change_percent5m")] public decimal? Change5m { get; init; }
    [JsonPropertyName("price_change_percent1h")] public decimal? Change1h { get; init; }
    public decimal? HolderCount { get; init; }
    [JsonPropertyName("top_10_holder_rate")] public decimal? Top10HolderRate { get; init; }
    public decimal? SmartDegenCount { get; init; }
    public decimal? RenownedCount { get; init; }
    public decimal? SniperCount { get; init; }
    public decimal? BundlerRate { get; init; }
    public decimal? BundlerTraderAmountRate { get; init; }
    public decimal? RatTraderAmountRate { get; init; }
    public decimal? BotDegenRate { get; init; }
    public decimal? FreshWalletRate { get; init; }
    public decimal? RugRatio { get; init; }
    public bool? IsWashTrading { get; init; }
    public bool? RenouncedMint { get; init; }
    public bool? RenouncedFreezeAccount { get; init; }
    public decimal? ImageDup { get; init; }
    public string? Creator { get; init; }
    public string? CreatorTokenStatus { get; init; }
    public decimal? CreatorBalanceRate { get; init; }
    public decimal? DevTeamHoldRate { get; init; }
    public decimal? CreatorCreatedCount { get; init; }
    public decimal? CreatorCreatedOpenRatio { get; init; }
    public bool? CtoFlag { get; init; }
    public string? LaunchpadPlatform { get; init; }
    public decimal? Progress { get; init; }
    public decimal? OpenTimestamp { get; init; }
    public decimal? CreatedTimestamp { get; init; }
    public decimal? CreationTimestamp { get; init; }
    public string? TwitterUsername { get; init; }
    public string? Twitter { get; init; }
    public decimal? XUserFollower { get; init; }
    public string? Website { get; init; }
    public string? Telegram { get; init; }
    public decimal? VisitingCount { get; init; }
}

public sealed record GmgnRank(GmgnRankInner? Data);

public sealed record GmgnRankInner(IReadOnlyList<GmgnCoinRow>? Rank);

public sealed record GmgnSearches(IReadOnlyList<GmgnCoinRow>? Tokens);

public sealed record GmgnTrenches(
    IReadOnlyList<GmgnCoinRow>? NewCreation, IReadOnlyList<GmgnCoinRow>? NearCompletion,
    IReadOnlyList<GmgnCoinRow>? Pump, IReadOnlyList<GmgnCoinRow>? Completed);

public sealed record GmgnTrades(IReadOnlyList<GmgnTradeRow>? List);

public sealed record GmgnTradeRow(
    string? TransactionHash, string? Maker, string? Side, decimal? AmountUsd, decimal? PriceUsd, decimal? Timestamp,
    string? BaseAddress, GmgnTradedToken? BaseToken, GmgnMaker? MakerInfo);

public sealed record GmgnTradedToken(string? Symbol, string? Logo, decimal? TotalSupply, string? Launchpad);

public sealed record GmgnMaker(string? Name, string? TwitterUsername, string? TwitterName, string? Avatar, IReadOnlyList<string?>? Tags);

public sealed record GmgnSignalRow(
    string? Id, string? TokenAddress, decimal? SignalType, decimal? TriggerAt, decimal? TriggerMc, decimal? MarketCap,
    decimal? SignalTimes, GmgnCoinRow? Data);

public sealed record GmgnCalls(IReadOnlyList<GmgnCallRow>? List);

public sealed record GmgnCallRow(
    string? Ulid, string? CallWallet, string? CallToken, decimal? CallMc, GmgnThesis? CallThesis, decimal? CreateTime,
    decimal? Multiplier, decimal? PriceChange, string? TokenSymbol, string? TokenLogo, decimal? TokenMarketCap,
    string? TwitterUsername, string? DisplayName, string? WalletAvatar, bool? IsKol, decimal? CallerFollowerCount,
    decimal? CurrentHoldingUsd, decimal? SoldAmount);

public sealed record GmgnThesis(string? SourceContent);

public sealed record GmgnWalletStats(
    decimal? RealizedProfit, decimal? RealizedProfitPnl, decimal? Buy, decimal? Sell, GmgnPnl? PnlStat);

public sealed record GmgnPnl(
    decimal? TokenNum, decimal? Winrate, decimal? AvgHoldingPeriod,
    [property: JsonPropertyName("pnl_lt_nd5_num")] decimal? LostOverHalf,
    [property: JsonPropertyName("pnl_2x_5x_num")] decimal? Doubled,
    [property: JsonPropertyName("pnl_gt_5x_num")] decimal? Fivefold);

public sealed record GmgnCandles(IReadOnlyList<GmgnCandle>? List);

public sealed record GmgnCandle(decimal? Time, decimal? Open, decimal? High, decimal? Low, decimal? Close, decimal? Volume);

public sealed record GmgnWallets(IReadOnlyList<GmgnWallet>? List);

public sealed record GmgnWallet(
    string? Address, decimal? AddrType, string? Name, string? TwitterUsername, string? Avatar,
    IReadOnlyList<string?>? Tags, IReadOnlyList<string?>? MakerTokenTags,
    decimal? BuyVolumeCur, decimal? SellVolumeCur, decimal? UsdValue, decimal? AmountPercentage, decimal? SellAmountPercentage,
    decimal? Profit, decimal? ProfitChange, decimal? StartHoldingAt, decimal? LastActiveTimestamp);

public sealed record GmgnCreated(
    decimal? InnerCount, decimal? OpenCount, GmgnBest? CreatorAthInfo, IReadOnlyList<GmgnCreatedCoin>? Tokens);

public sealed record GmgnBest(decimal? AthMc, string? TokenSymbol);

public sealed record GmgnCreatedCoin(
    string? TokenAddress, string? Symbol, string? Logo, decimal? CreateTimestamp, bool? IsOpen, decimal? MarketCap,
    decimal? TokenAthMc, decimal? PoolLiquidity);

public sealed record GmgnTokenInfo(
    string? Address, string? Symbol, string? Name, string? Logo, decimal? HolderCount, decimal? CirculatingSupply, decimal? Liquidity,
    decimal? OpenTimestamp, decimal? CreationTimestamp, decimal? ImageDupCount, decimal? VisitingCount, string? LaunchpadPlatform, decimal? LaunchpadProgress,
    decimal? AthPrice, GmgnTokenPrice? Price, GmgnDev? Dev, GmgnLinks? Link, GmgnTokenStat? Stat, GmgnWalletTags? WalletTagsStat);

public sealed record GmgnTokenPrice(
    decimal? Price,
    [property: JsonPropertyName("price_5m")] decimal? Price5m,
    [property: JsonPropertyName("price_1h")] decimal? Price1h,
    [property: JsonPropertyName("volume_1h")] decimal? Volume1h,
    [property: JsonPropertyName("buys_1h")] decimal? Buys1h,
    [property: JsonPropertyName("sells_1h")] decimal? Sells1h);

public sealed record GmgnDev(string? CreatorAddress, string? CreatorTokenStatus, bool? CtoFlag);

public sealed record GmgnLinks(string? TwitterUsername, string? Website, string? Telegram);

public sealed record GmgnTokenStat(
    [property: JsonPropertyName("top_10_holder_rate")] decimal? Top10HolderRate,
    decimal? TopRatTraderPercentage, decimal? TopBundlerTraderPercentage, decimal? BotDegenRate, decimal? FreshWalletRate,
    decimal? CreatorHoldRate);

public sealed record GmgnWalletTags(decimal? SmartWallets, decimal? RenownedWallets, decimal? SniperWallets);

public sealed record GmgnSecurity(bool? RenouncedMint, bool? RenouncedFreezeAccount);
