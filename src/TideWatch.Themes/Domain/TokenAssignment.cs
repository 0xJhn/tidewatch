namespace TideWatch.Themes.Domain;

/// <summary>A token we have seen and the theme it is in.</summary>
public sealed class TokenAssignment
{
    private const int MaxTitleLength = 100;
    private const int MaxDescriptionLength = 2000;

    private TokenAssignment() { }

    public TokenAssignment(string tokenAddress, DateTimeOffset firstSeenAt)
    {
        TokenAddress = tokenAddress;
        FirstSeenAt = firstSeenAt.ToUniversalTime();
    }

    public string TokenAddress { get; private set; } = "";
    public string Name { get; private set; } = "";
    public string Symbol { get; private set; } = "";
    public string Description { get; private set; } = "";
    public string? ThemeHint { get; private set; }
    public DateTimeOffset FirstSeenAt { get; private set; }
    public DateTimeOffset LastSeenAt { get; private set; }

    public string ThemeSlug { get; private set; } = "";
    public AssignmentMethod Method { get; private set; }
    public DateTimeOffset AssignedAt { get; private set; }

    public DateTimeOffset? AnnouncedAt { get; private set; }
    public DateTimeOffset? AskedCopilotAt { get; private set; }

    public bool IsManual => Method == AssignmentMethod.Manual;

    /// <summary>Takes over the latest metadata. Events can arrive out of order, so older ones are ignored.</summary>
    public void Observe(string? name, string? symbol, string? description, string? themeHint, DateTimeOffset observedAt)
    {
        if (observedAt < LastSeenAt)
        {
            return;
        }

        Name = SafeText.Clean(name, MaxTitleLength);
        Symbol = SafeText.Clean(symbol, MaxTitleLength);
        Description = SafeText.Clean(description, MaxDescriptionLength);
        ThemeHint = themeHint is null ? null : SafeText.Clean(themeHint, MaxTitleLength);
        LastSeenAt = observedAt.ToUniversalTime();
    }

    /// <returns>Whether anything changed.</returns>
    public bool AssignTo(string themeSlug, AssignmentMethod method, DateTimeOffset now)
    {
        if (ThemeSlug == themeSlug && Method == method)
        {
            return false;
        }

        ThemeSlug = themeSlug;
        Method = method;
        AssignedAt = now;
        return true;
    }

    public void MarkAnnounced(DateTimeOffset now) => AnnouncedAt = now;

    public void MarkAskedCopilot(DateTimeOffset now) => AskedCopilotAt = now;
}
