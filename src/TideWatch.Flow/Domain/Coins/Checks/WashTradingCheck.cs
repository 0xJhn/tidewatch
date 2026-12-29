namespace TideWatch.Flow.Domain.Coins.Checks;

public sealed class WashTradingCheck : ICoinCheck
{
    private const string Label = "Real volume";

    public CheckResult? Run(Coin coin) => coin.IsWashTraded switch
    {
        true => new("wash-trading", Label, CheckLevel.Fail, "GMGN marks this coin's volume as faked"),
        false => new("wash-trading", Label, CheckLevel.Pass, "No faked volume found by GMGN"),
        null => null,
    };
}
