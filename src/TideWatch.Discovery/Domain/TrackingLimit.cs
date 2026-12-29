namespace TideWatch.Discovery.Domain;

/// <summary>Decides which tokens to drop when more are tracked than we can refresh.</summary>
public static class TrackingLimit
{
    private static readonly TimeSpan GracePeriod = TimeSpan.FromHours(1);

    /// <summary>The quietest go first. Tokens in their first hour only go when nothing else is left.</summary>
    public static IReadOnlyList<Token> SelectOverflow(
        IReadOnlyCollection<Token> tokens, int maxTracked, DateTimeOffset now) =>
        [.. tokens
            .OrderBy(t => now - t.FirstSeenAt < GracePeriod)
            .ThenBy(t => t.VolumeH24)
            .Take(Math.Max(0, tokens.Count - maxTracked))];
}
