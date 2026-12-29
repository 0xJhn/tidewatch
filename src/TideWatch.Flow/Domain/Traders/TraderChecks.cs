namespace TideWatch.Flow.Domain.Traders;

/// <summary>One question to ask before following a wallet. Null means the figures can't answer it.</summary>
public interface ITraderCheck
{
    CheckResult? Run(TraderStats stats);
}

public sealed class RecordCheck : ITraderCheck
{
    public CheckResult? Run(TraderStats stats) => stats.WinRate is not { } rate ? null
        : new("record", "Enough history", stats.Coins >= 20 ? CheckLevel.Pass : CheckLevel.Warn,
            $"{stats.Coins:N0} coins in 7 days, {rate * 100:0}% of the closed ones made money");
}

public sealed class EdgeCheck : ITraderCheck
{
    public CheckResult? Run(TraderStats stats) => stats.ProfitUsd is not { } profit ? null
        : new("edge", "Making money now", profit > 0 ? CheckLevel.Pass : CheckLevel.Fail,
            profit > 0 ? $"Up ${profit:N0} in 7 days" : $"Down ${-profit:N0} in 7 days");
}

/// <summary>A wallet that is out again within a minute can't be followed by hand, however good it is.</summary>
public sealed class PaceCheck : ITraderCheck
{
    private static readonly TimeSpan TooFast = TimeSpan.FromMinutes(1);
    private static readonly TimeSpan Comfortable = TimeSpan.FromMinutes(5);

    public CheckResult? Run(TraderStats stats)
    {
        if (stats.HoldSeconds is not { } seconds)
        {
            return null;
        }

        var hold = TimeSpan.FromSeconds(seconds);
        var level = hold < TooFast ? CheckLevel.Fail : hold < Comfortable ? CheckLevel.Warn : CheckLevel.Pass;
        var time = hold.TotalHours >= 48 ? $"{hold.TotalDays:0} days"
            : hold.TotalMinutes >= 120 ? $"{hold.TotalHours:0} hours"
            : hold.TotalMinutes >= 2 ? $"{hold.TotalMinutes:0} minutes"
            : $"{hold.TotalSeconds:0} seconds";
        return new("pace", "Slow enough to follow", level, $"Holds a coin for about {time}");
    }
}

public sealed class LossCheck : ITraderCheck
{
    public CheckResult? Run(TraderStats stats)
    {
        if (stats.Coins == 0)
        {
            return null;
        }

        var share = (decimal)stats.BigLosses / stats.Coins;
        var level = share >= 0.25m ? CheckLevel.Fail : share >= 0.1m ? CheckLevel.Warn : CheckLevel.Pass;
        return new("losses", "Cuts losses", level, $"{share * 100:0}% of its coins lost more than half");
    }
}

public sealed class TraderInspector(IEnumerable<ITraderCheck> checks)
{
    public IReadOnlyList<CheckResult> Inspect(TraderStats? stats) =>
        stats is null ? [] : [.. checks.Select(c => c.Run(stats)).OfType<CheckResult>()];
}
