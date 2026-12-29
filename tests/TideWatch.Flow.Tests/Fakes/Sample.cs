using TideWatch.Flow.Domain.Coins;
using TideWatch.Flow.Domain.Trades;

namespace TideWatch.Flow.Tests.Fakes;

internal static class Sample
{
    public static readonly DateTimeOffset Noon = new(2026, 12, 29, 12, 0, 0, TimeSpan.Zero);

    /// <summary>A valid, made-up address that ends in the given letters. Real ones never contain a small L.</summary>
    public static string Address(string ending) => new string('A', 40 - ending.Length) + ending.Replace('l', 'L');

    public static Coin Coin(string name = "coin") => new() { Address = Address(name), Name = name, Symbol = name.ToUpperInvariant() };

    /// <summary>A coin that passes every check.</summary>
    public static Coin GoodCoin(string name = "good") => Coin(name) with
    {
        LiquidityUsd = 80_000, Top10Share = 0.1m, BundledShare = 0.05m, InsiderShare = 0, RugRisk = 0, BotShare = 0.2m,
        IsWashTraded = false, MintRevoked = true, FreezeRevoked = true, SameImageCoins = 0, CreatorShare = 0.01m,
        CreatorCoins = 1, CreatorGraduatedShare = 1, Progress = 1, Change1h = 10, VolumeUsd = 100_000,
    };

    public static Trade Buy(string wallet, string coin = "coin", int minute = 0, decimal usd = 100, WalletKind kind = WalletKind.Smart, decimal price = 1) =>
        Trade(TradeSide.Buy, wallet, coin, minute, usd, kind, price);

    public static Trade Sell(string wallet, string coin = "coin", int minute = 0, decimal usd = 100, WalletKind kind = WalletKind.Smart, decimal price = 1) =>
        Trade(TradeSide.Sell, wallet, coin, minute, usd, kind, price);

    /// <param name="minute">Minutes after noon. Negative is before.</param>
    private static Trade Trade(TradeSide side, string wallet, string coin, int minute, decimal usd, WalletKind kind, decimal price) => new(
        $"{side}:{wallet}:{coin}:{minute}", Noon.AddMinutes(minute), wallet, kind, side, Address(coin), coin.ToUpperInvariant(), null, usd, price, 50_000);

    public static IReadOnlyList<Candle> Candles(params decimal[] closes) =>
        [.. closes.Select((close, i) => new Candle(Noon.AddMinutes(i), close, close * 1.01m, close * 0.99m, close, 100))];
}
