namespace TideWatch.Flow.Domain.Coins.Checks;

/// <summary>A share of the coin or its trading that is fine when low and bad when high.</summary>
public sealed class ShareCheck(
    string code, string label, string what, Func<Coin, decimal?> share, decimal warnFrom, decimal? failFrom) : ICoinCheck
{
    public CheckResult? Run(Coin coin)
    {
        if (share(coin) is not { } value)
        {
            return null;
        }

        var level = value >= failFrom ? CheckLevel.Fail : value >= warnFrom ? CheckLevel.Warn : CheckLevel.Pass;
        return new CheckResult(code, label, level, $"{value * 100:0}% {what}");
    }

    /// <summary>The limits GMGN itself screens with, plus a softer warning below each.</summary>
    public static IReadOnlyList<ICoinCheck> Defaults { get; } =
    [
        new ShareCheck("top-holders", "Top 10 holders", "of the supply sits with the ten biggest wallets", c => c.Top10Share, 0.2m, 0.5m),
        new ShareCheck("bundled", "Bundled buying", "was bought by bundled wallets", c => c.BundledShare, 0.2m, 0.4m),
        new ShareCheck("insiders", "Insider trading", "of trading comes from likely insiders", c => c.InsiderShare, 0.1m, 0.3m),
        new ShareCheck("rug-risk", "GMGN rug score", "on GMGN's own rug scale", c => c.RugRisk, 0.1m, 0.3m),
        new ShareCheck("bots", "Bots", "of trading comes from bots", c => c.BotShare, 0.6m, null),
    ];
}
