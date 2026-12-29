namespace TideWatch.Discovery.Application;

public interface ITokenQueries
{
    Task<Page<TokenView>> SearchAsync(
        string? search, TokenSort sort, bool descending, int skip, int take, CancellationToken cancellationToken);

    Task<TokenView?> FindAsync(string address, CancellationToken cancellationToken);

    /// <summary>Snapshots since a moment, oldest first, or null when the token is not tracked.</summary>
    Task<IReadOnlyList<SnapshotView>?> GetSnapshotsAsync(
        string address, DateTimeOffset since, CancellationToken cancellationToken);

    Task<int> CountAsync(CancellationToken cancellationToken);
}
