using TideWatch.Themes.Domain;

namespace TideWatch.Themes.Application;

public interface IThemeRepository
{
    Task<List<Theme>> ListAsync(CancellationToken cancellationToken);
    void Add(Theme theme);
    void Remove(Theme theme);
}

public interface ITokenRepository
{
    Task<TokenAssignment?> FindAsync(string tokenAddress, CancellationToken cancellationToken);
    Task<List<TokenAssignment>> ListAsync(CancellationToken cancellationToken);

    /// <summary>Tokens that no classifier could place. Leaves out those the owner unsorted by hand.</summary>
    Task<List<TokenAssignment>> ListUnsortedAsync(DateTimeOffset seenSince, CancellationToken cancellationToken);

    void Add(TokenAssignment token);
}

public interface ICopilotUsageRepository
{
    Task<CopilotUsage> GetOrAddAsync(DateOnly day, CancellationToken cancellationToken);
}

/// <summary>Saves all pending changes and tells other services the current theme of the given tokens.</summary>
public interface IChangePublisher
{
    Task SaveAndAnnounceAsync(
        IReadOnlyCollection<TokenAssignment> tokens,
        IReadOnlyCollection<Theme> themes,
        CancellationToken cancellationToken);
}
