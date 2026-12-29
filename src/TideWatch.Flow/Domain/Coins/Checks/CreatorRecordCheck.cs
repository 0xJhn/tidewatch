namespace TideWatch.Flow.Domain.Coins.Checks;

/// <summary>Catches people who launch coin after coin that never makes it off the launch curve.</summary>
public sealed class CreatorRecordCheck : ICoinCheck
{
    private const int ManyCoins = 5;
    private const int Factory = 20;
    private const decimal HardlyAny = 0.05m;

    public CheckResult? Run(Coin coin)
    {
        if (coin.CreatorCoins is not { } coins || coin.CreatorGraduatedShare is not { } graduated)
        {
            return null;
        }

        var detail = coins <= 1 ? "First coin from this creator" : $"{coins:N0} coins launched, {graduated * 100:0}% graduated";
        var level = graduated >= HardlyAny || coins < ManyCoins ? CheckLevel.Pass
            : coins < Factory ? CheckLevel.Warn
            : CheckLevel.Fail;
        return new("creator-record", "Creator's track record", level, detail);
    }
}
