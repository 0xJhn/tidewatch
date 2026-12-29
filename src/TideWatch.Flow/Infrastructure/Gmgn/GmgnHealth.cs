namespace TideWatch.Flow.Infrastructure.Gmgn;

/// <summary>Remembers how the last call went, for the System page.</summary>
public sealed class GmgnHealth
{
    private volatile GmgnReport _report = new(null, null, null, null, null);

    public GmgnReport Report => _report;

    public void Answered(DateTimeOffset at, int? limit, int? remaining) =>
        _report = new(at, limit ?? _report.Limit, remaining ?? _report.Remaining, null, null);

    public void Failed(GmgnException failure) =>
        _report = _report with { Problem = failure.Problem, Message = failure.Message };
}

public sealed record GmgnReport(
    DateTimeOffset? LastAnswerAt, int? Limit, int? Remaining, GmgnProblem? Problem, string? Message);
