using TideWatch.Themes.Contracts;
using TideWatch.Themes.Domain;

namespace TideWatch.Themes.Application;

/// <summary>Sorts a token when discovery reports it.</summary>
public sealed class TokenObserver(
    IThemeRepository themes,
    ITokenRepository tokens,
    ThemeSorter sorter,
    IChangePublisher publisher,
    TimeProvider clock)
{
    private static readonly TimeSpan RepeatAfter = TimeSpan.FromMinutes(5);

    public async Task ObserveAsync(TokenObserved observed, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var token = await tokens.FindAsync(observed.TokenAddress, cancellationToken);
        if (token is null)
        {
            token = new TokenAssignment(observed.TokenAddress, now);
            tokens.Add(token);
        }

        token.Observe(observed.Name, observed.Symbol, observed.Description, observed.ThemeHint, observed.ObservedAt);

        var allThemes = await themes.ListAsync(cancellationToken);
        var changed = sorter.Sort(token, allThemes);

        // Repeating an unchanged theme lets a restarted consumer with an in-memory database catch up.
        var isDue = token.AnnouncedAt is not { } last || now - last >= RepeatAfter;
        await publisher.SaveAndAnnounceAsync(changed || isDue ? [token] : [], allThemes, cancellationToken);
    }
}
