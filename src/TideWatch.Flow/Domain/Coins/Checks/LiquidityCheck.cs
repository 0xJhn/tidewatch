namespace TideWatch.Flow.Domain.Coins.Checks;

/// <summary>Can you get out again? Skipped on the launch curve, which always buys back.</summary>
public sealed class LiquidityCheck : ICoinCheck
{
    private const decimal Comfortable = 50_000;
    private const decimal TooThin = 10_000;

    public CheckResult? Run(Coin coin)
    {
        if (coin.IsLaunching || coin.LiquidityUsd is not { } liquidity)
        {
            return null;
        }

        var level = liquidity < TooThin ? CheckLevel.Fail : liquidity < Comfortable ? CheckLevel.Warn : CheckLevel.Pass;
        return new("liquidity", "Liquidity", level, $"${liquidity:N0} in the pool");
    }
}
