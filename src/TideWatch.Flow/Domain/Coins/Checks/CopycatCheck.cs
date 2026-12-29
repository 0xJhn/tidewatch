namespace TideWatch.Flow.Domain.Coins.Checks;

public sealed class CopycatCheck : ICoinCheck
{
    private const int Several = 3;

    public CheckResult? Run(Coin coin) => coin.SameImageCoins switch
    {
        null => null,
        >= Several and var others => new("copycat", "Original", CheckLevel.Warn, $"{others:N0} other coins use the same picture"),
        _ => new("copycat", "Original", CheckLevel.Pass, "Hardly any other coin uses this picture"),
    };
}
