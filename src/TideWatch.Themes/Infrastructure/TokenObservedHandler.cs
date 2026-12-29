using TideWatch.Themes.Application;
using TideWatch.Themes.Contracts;
using Wolverine.Attributes;

namespace TideWatch.Themes.Infrastructure;

public static class TokenObservedHandler
{
    // Two first sightings of one token can race: the second attempt finds what the first one stored.
    [RetryNow(typeof(Exception), 50, 100, 250)]
    public static Task HandleAsync(TokenObserved observed, ConflictRetry retry, CancellationToken cancellationToken) =>
        retry.RunAsync<TokenObserver>(o => o.ObserveAsync(observed, cancellationToken));
}
