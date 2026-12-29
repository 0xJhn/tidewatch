using TideWatch.Radar.Domain.Themes;
using TideWatch.Radar.Domain.Tokens;

namespace TideWatch.Radar.Application;

public interface ITokenStore
{
    /// <summary>
    /// Applies the changes to their tokens, creating a stub for unknown ones. Safe to call at the same time
    /// for the same token. Returns whether anything is different now.
    /// </summary>
    Task<bool> ApplyAsync(IReadOnlyCollection<ITokenChange> changes, CancellationToken cancellationToken);

    /// <summary>Tokens with recent market data. Read-only.</summary>
    Task<IReadOnlyList<TrackedToken>> GetFreshAsync(DateTimeOffset at, CancellationToken cancellationToken);

    /// <summary>Every theme that has a token, fresh or not. Leaves out unsorted.</summary>
    Task<IReadOnlyList<Theme>> GetThemesAsync(CancellationToken cancellationToken);
}
