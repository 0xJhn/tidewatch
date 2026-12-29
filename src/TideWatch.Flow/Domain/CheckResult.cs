namespace TideWatch.Flow.Domain;

public enum CheckLevel
{
    Pass,
    Warn,
    Fail,
}

/// <summary>One question that was asked about a coin or a trader, with the number that decided it.</summary>
public sealed record CheckResult(string Code, string Label, CheckLevel Level, string Detail);
