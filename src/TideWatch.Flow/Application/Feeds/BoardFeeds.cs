using TideWatch.Flow.Domain.Narratives;

namespace TideWatch.Flow.Application.Feeds;

/// <summary>The short windows, where minutes matter.</summary>
public sealed class FastTrendingFeed(IBoardSource source, LiveBoards boards) : IFeed
{
    public Task<int> RunAsync(CancellationToken cancellationToken) =>
        Trending.RefreshAsync(["5m", LiveBoards.Hour], source, boards, cancellationToken);
}

public sealed class SlowTrendingFeed(IBoardSource source, LiveBoards boards) : IFeed
{
    public Task<int> RunAsync(CancellationToken cancellationToken) =>
        Trending.RefreshAsync(["6h", "24h"], source, boards, cancellationToken);
}

internal static class Trending
{
    public static async Task<int> RefreshAsync(
        IReadOnlyList<string> windows, IBoardSource source, LiveBoards boards, CancellationToken cancellationToken)
    {
        var found = 0;
        foreach (var window in windows)
        {
            var coins = await source.GetTrendingAsync(window, cancellationToken);
            boards.Replace(window, coins);
            found += coins.Count;
        }

        return found;
    }
}

public sealed class SearchedFeed(IBoardSource source, LiveBoards boards) : IFeed
{
    public async Task<int> RunAsync(CancellationToken cancellationToken)
    {
        var coins = await source.GetSearchedAsync(cancellationToken);
        boards.Replace(LiveBoards.Searched, coins);
        return coins.Count;
    }
}

public sealed class LaunchFeed(IBoardSource source, LiveBoards boards, RecentItems<Launch> launches) : IFeed
{
    public async Task<int> RunAsync(CancellationToken cancellationToken)
    {
        var found = await source.GetLaunchesAsync(cancellationToken);
        boards.Replace(LiveBoards.New, found.New);
        boards.Replace(LiveBoards.Graduating, found.Graduating);
        boards.Replace(LiveBoards.Graduated, found.Graduated);
        launches.Merge(found.Launches);
        return found.New.Count + found.Graduating.Count + found.Graduated.Count;
    }
}
