namespace TideWatch.Flow.Domain.Coins;

/// <summary>One question about a coin. Returns null when the answer isn't known: silence is not a pass.</summary>
public interface ICoinCheck
{
    CheckResult? Run(Coin coin);
}
