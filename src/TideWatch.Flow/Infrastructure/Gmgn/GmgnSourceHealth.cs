using TideWatch.Flow.Application;

namespace TideWatch.Flow.Infrastructure.Gmgn;

public sealed class GmgnSourceHealth(GmgnOptions options, GmgnHealth health, GmgnPause pause) : ISourceHealth
{
    public SourceHealth Get()
    {
        var report = health.Report;
        return new(options.HasKey, report.LastAnswerAt, pause.Until,
            options.HasKey ? report.Problem?.ToString() : nameof(GmgnProblem.NoKey), report.Message,
            report.Limit, report.Remaining);
    }
}
