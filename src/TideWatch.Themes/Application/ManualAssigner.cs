using TideWatch.Themes.Domain;

namespace TideWatch.Themes.Application;

/// <summary>Puts a token in a theme by hand. This always wins over the classifiers.</summary>
public sealed class ManualAssigner(
    IThemeRepository themes,
    ITokenRepository tokens,
    IChangePublisher publisher,
    TimeProvider clock)
{
    public async Task AssignAsync(string tokenAddress, string themeSlug, CancellationToken cancellationToken)
    {
        var token = await tokens.FindAsync(tokenAddress, cancellationToken)
                    ?? throw new NotFoundException($"There is no token '{tokenAddress}'.");
        var all = await themes.ListAsync(cancellationToken);
        if (all.All(t => t.Slug != themeSlug))
        {
            throw new NotFoundException($"There is no theme '{themeSlug}'.");
        }

        var changed = token.AssignTo(themeSlug, AssignmentMethod.Manual, clock.GetUtcNow());
        await publisher.SaveAndAnnounceAsync(changed ? [token] : [], all, cancellationToken);
    }
}
