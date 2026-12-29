namespace TideWatch.Flow.Application.Feeds;

/// <summary>One thing that is fetched or worked out again and again. Add a monitor by adding a feed and registering it.</summary>
public interface IFeed
{
    /// <returns>How many items were found.</returns>
    Task<int> RunAsync(CancellationToken cancellationToken);
}
