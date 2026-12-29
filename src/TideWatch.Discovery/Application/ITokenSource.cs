using TideWatch.Discovery.Domain;

namespace TideWatch.Discovery.Application;

/// <summary>A place where new tokens show up. Add a source by adding a class and registering it.</summary>
public interface ITokenSource
{
    string Name { get; }

    Task<IReadOnlyList<TokenCandidate>> FindAsync(CancellationToken cancellationToken);
}
