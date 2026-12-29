using TideWatch.Discovery.Application;
using TideWatch.Discovery.Domain;

namespace TideWatch.Discovery.Tests.Fakes;

public sealed class FakeSource(string name, Func<IReadOnlyList<TokenCandidate>> find) : ITokenSource
{
    public string Name => name;

    public Task<IReadOnlyList<TokenCandidate>> FindAsync(CancellationToken cancellationToken) =>
        Task.FromResult(find());
}
