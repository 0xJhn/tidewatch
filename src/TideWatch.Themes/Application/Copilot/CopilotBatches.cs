using Microsoft.Extensions.Options;
using TideWatch.Themes.Domain;

namespace TideWatch.Themes.Application.Copilot;

public sealed record CopilotBatch(IReadOnlyList<TokenAssignment> Tokens, IReadOnlyList<Theme> Themes);

/// <summary>Chooses which tokens Copilot is asked about, within the daily limit, and stores its answers.</summary>
public sealed class CopilotBatches(
    IThemeRepository themes,
    ITokenRepository tokens,
    ICopilotUsageRepository usage,
    IChangePublisher publisher,
    IOptions<CopilotOptions> options,
    TimeProvider clock)
{
    private const int MaxTokens = 20;
    private static readonly TimeSpan StillActive = TimeSpan.FromHours(6);
    private static readonly TimeSpan MaxWait = TimeSpan.FromHours(1);

    /// <summary>
    /// Marks the tokens as asked and counts the prompt before it is sent, so a failure can never repeat either.
    /// </summary>
    /// <returns>Null when there is nothing worth a prompt yet, or today's prompts are used up.</returns>
    public async Task<CopilotBatch?> ReserveAsync(CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var today = await usage.GetOrAddAsync(DateOnly.FromDateTime(now.UtcDateTime), cancellationToken);
        if (today.Prompts >= options.Value.DailyPromptLimit)
        {
            return null;
        }

        var waiting = (await tokens.ListUnsortedAsync(now - StillActive, cancellationToken))
            .Where(t => t.AskedCopilotAt is null)
            .OrderBy(t => t.FirstSeenAt)
            .Take(MaxTokens)
            .ToList();

        // Prompts are scarce: send a full batch, or a smaller one when a token has waited long enough.
        if (waiting.Count == 0 || (waiting.Count < MaxTokens && now - waiting[0].FirstSeenAt < MaxWait))
        {
            return null;
        }

        waiting.ForEach(t => t.MarkAskedCopilot(now));
        today.CountPrompt();
        var allThemes = await themes.ListAsync(cancellationToken);
        await publisher.SaveAndAnnounceAsync([], allThemes, cancellationToken);
        return new CopilotBatch(waiting, allThemes);
    }

    public async Task ApplyAsync(IReadOnlyDictionary<string, string> themeByToken, CancellationToken cancellationToken)
    {
        var allThemes = await themes.ListAsync(cancellationToken);
        var changed = new List<TokenAssignment>();
        foreach (var (address, slug) in themeByToken)
        {
            // The owner or a keyword may have been faster than Copilot.
            if (await tokens.FindAsync(address, cancellationToken) is { IsManual: false, ThemeSlug: Theme.UnsortedSlug } token
                && allThemes.Any(t => t.Slug == slug)
                && token.AssignTo(slug, AssignmentMethod.Copilot, clock.GetUtcNow()))
            {
                changed.Add(token);
            }
        }

        await publisher.SaveAndAnnounceAsync(changed, allThemes, cancellationToken);
    }
}
