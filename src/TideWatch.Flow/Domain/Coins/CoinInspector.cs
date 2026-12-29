namespace TideWatch.Flow.Domain.Coins;

public enum CoinVerdict
{
    /// <summary>Too few answers to say anything.</summary>
    Unknown,
    Clean,
    Careful,
    Risky,
}

public sealed record Inspection(CoinVerdict Verdict, IReadOnlyList<CheckResult> Checks);

/// <summary>
/// Runs every check. A single failure makes a coin Risky, however good the rest looks,
/// because one way to lose everything is enough.
/// </summary>
public sealed class CoinInspector(IEnumerable<ICoinCheck> checks)
{
    private const int FewestAnswers = 4;
    private const int WarningsForCareful = 2;

    public Inspection Inspect(Coin coin)
    {
        var results = checks.Select(c => c.Run(coin)).OfType<CheckResult>().OrderByDescending(r => r.Level).ToList();
        return new Inspection(Judge(results), results);
    }

    private static CoinVerdict Judge(List<CheckResult> results)
    {
        if (results.Any(r => r.Level == CheckLevel.Fail))
        {
            return CoinVerdict.Risky;
        }

        if (results.Count < FewestAnswers)
        {
            return CoinVerdict.Unknown;
        }

        return results.Count(r => r.Level == CheckLevel.Warn) >= WarningsForCareful ? CoinVerdict.Careful : CoinVerdict.Clean;
    }
}
