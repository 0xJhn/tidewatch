namespace TideWatch.Trust.Domain;

/// <summary>
/// Every number the scoring depends on, bound to the "Trust:Thresholds" configuration section.
/// These are starting guesses from two looks at about 30 trending Solana pools on 2026-12-29, not proven limits.
/// </summary>
public sealed class FlagThresholds
{
    /// <summary>Below these, a token is too quiet for its ratios to mean anything.</summary>
    public decimal MinVolumeH1 { get; init; } = 5_000;
    public int MinTradesH1 { get; init; } = 100;

    /// <summary>Most pools had 1 to 4 trades per trader; the odd ones had 9 to 13.</summary>
    public decimal TradesPerTrader { get; init; } = 6;
    public int RepeatTradersWeight { get; init; } = 2;

    /// <summary>Hourly volume as a multiple of liquidity. One fast-rising pool reached 7, the rest stayed under 2.</summary>
    public decimal VolumeToLiquidity { get; init; } = 5;
    public int ThinLiquidityWeight { get; init; } = 1;

    /// <summary>
    /// From this multiple the clue is Medium by itself. The owner's choice: three busy tokens had 22 to 35.
    /// A coin that really goes viral can get here too, so half its volume still counts.
    /// </summary>
    public decimal ExtremeVolumeToLiquidity { get; init; } = 20;
    public int ExtremeThinLiquidityWeight { get; init; } = 2;

    /// <summary>
    /// Dollars of liquidity under which a pool counts as emptied. The emptied pools seen live had less than 1.
    /// The weight makes it Medium by itself, and High together with any other clue.
    /// </summary>
    public decimal EmptyPoolBelowUsd { get; init; } = 100;
    public int EmptyPoolWeight { get; init; } = 3;

    /// <summary>A price that moved at most this many percent although this multiple of liquidity was traded.</summary>
    public decimal FlatPricePercent { get; init; } = 1;
    public decimal FlatPriceVolumeToLiquidity { get; init; } = 0.5m;
    public int FlatPriceWeight { get; init; } = 1;

    /// <summary>
    /// How far, in percentage points, the share of buys may be from 50 to count as balanced.
    /// Needs more trades than the other clues, because small samples are often balanced by luck.
    /// </summary>
    public decimal BalancedWithinPoints { get; init; } = 2;
    public int BalancedMinTradesH1 { get; init; } = 300;
    public int BalancedTradesWeight { get; init; } = 1;

    /// <summary>Percent of holders in linked wallets. Six tokens sampled had 0.8 to 4.7.</summary>
    public decimal LinkedWalletsPercent { get; init; } = 5;
    public int MinLinkedWallets { get; init; } = 20;
    public int LinkedInsidersWeight { get; init; } = 1;

    /// <summary>GMGN sees the wallets behind the trades, so its word makes a token Medium by itself.</summary>
    public int WashTradingWeight { get; init; } = 3;

    /// <summary>Total weight from which a token is Medium or High.</summary>
    public int MediumFrom { get; init; } = 2;
    public int HighFrom { get; init; } = 4;
}
