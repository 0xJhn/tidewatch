namespace TideWatch.Discovery.Domain;

/// <summary>A token a source came across, with whatever that source knows about it.</summary>
public sealed record TokenCandidate(
    string Address, string? Description = null, string? ImageUrl = null, string? ThemeHint = null);
