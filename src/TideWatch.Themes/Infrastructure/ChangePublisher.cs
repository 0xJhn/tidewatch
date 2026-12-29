using TideWatch.ServiceDefaults.Persistence;
using TideWatch.Themes.Application;
using TideWatch.Themes.Contracts;
using TideWatch.Themes.Domain;

namespace TideWatch.Themes.Infrastructure;

public sealed class ChangePublisher(IEventOutbox<ThemesDbContext> outbox, TimeProvider clock) : IChangePublisher
{
    public Task SaveAndAnnounceAsync(
        IReadOnlyCollection<TokenAssignment> tokens,
        IReadOnlyCollection<Theme> themes,
        CancellationToken cancellationToken)
    {
        var themeBySlug = themes.ToDictionary(t => t.Slug);
        var now = clock.GetUtcNow();
        var events = new List<ThemeAssigned>();
        foreach (var token in tokens)
        {
            var theme = themeBySlug[token.ThemeSlug];
            token.MarkAnnounced(now);
            events.Add(new ThemeAssigned(
                token.TokenAddress, theme.Slug, theme.Name, theme.Icon, token.Method, token.AssignedAt));
        }

        return outbox.SaveAndPublishAsync(events, cancellationToken);
    }
}
