namespace TideWatch.Flow.Infrastructure.Gmgn;

/// <summary>
/// Stops every call for a while. Calling during a rate-limit wait makes GMGN extend it, and a refused key
/// stays refused, so one bad answer has to silence all the other callers too.
/// </summary>
public sealed class GmgnPause(TimeProvider clock)
{
    private readonly Lock _gate = new();
    private (DateTimeOffset Until, GmgnProblem Problem, string Message)? _pause;

    public DateTimeOffset? Until => Active?.Until;

    /// <summary>The later moment wins, so two refusals arriving together cannot shorten the wait.</summary>
    public void Extend(DateTimeOffset until, GmgnProblem problem, string message)
    {
        lock (_gate)
        {
            if (_pause is not { } current || until > current.Until)
            {
                _pause = (until, problem, message);
            }
        }
    }

    public void ThrowIfActive()
    {
        if (Active is { } pause)
        {
            throw new GmgnException(pause.Problem, pause.Message);
        }
    }

    private (DateTimeOffset Until, GmgnProblem Problem, string Message)? Active
    {
        get
        {
            lock (_gate)
            {
                return _pause is { } pause && pause.Until > clock.GetUtcNow() ? pause : null;
            }
        }
    }
}
