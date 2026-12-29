using TideWatch.Flow.Application;
using TideWatch.Flow.Application.Feeds;
using TideWatch.Flow.Infrastructure.Gmgn;

namespace TideWatch.Flow.Infrastructure;

/// <summary>Runs a feed and writes down how it went. A refusal by GMGN is expected now and then, so it gets one line, not a stack trace.</summary>
public sealed class FeedRunner(FeedLog log, TimeProvider clock, ILogger<FeedRunner> logger)
{
    public async Task RunAsync(string name, IFeed feed, CancellationToken cancellationToken)
    {
        try
        {
            log.Ran(name, clock.GetUtcNow(), await feed.RunAsync(cancellationToken));
        }
        catch (GmgnException refusal)
        {
            log.Failed(name, refusal.Message);
            if (refusal.Problem != GmgnProblem.NoKey)
            {
                logger.LogWarning("{Feed} skipped: {Reason}", name, refusal.Message);
            }
        }
        catch (Exception) when (!cancellationToken.IsCancellationRequested)
        {
            log.Failed(name, "Something went wrong inside TideWatch. The log has the details.");
            throw;
        }
    }
}
