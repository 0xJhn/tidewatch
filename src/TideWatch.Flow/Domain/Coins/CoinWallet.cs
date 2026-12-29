namespace TideWatch.Flow.Domain.Coins;

/// <summary>One wallet's position in one coin.</summary>
/// <param name="ProfitShare">Profit compared with what it paid. 0.5 means half on top.</param>
/// <param name="SoldShare">How much of what it bought has been sold again, from 0 to 1.</param>
public sealed record CoinWallet(
    string Wallet, string? Name, string? XHandle, string? AvatarUrl, IReadOnlyList<string> Tags,
    decimal BoughtUsd, decimal SoldUsd, decimal? HoldingUsd, decimal? SupplyShare, decimal? SoldShare,
    decimal? ProfitUsd, decimal? ProfitShare, DateTimeOffset? FirstBuyAt, DateTimeOffset? LastActiveAt);
