namespace TideWatch.Discovery.Domain;

/// <summary>A tracked token. Its name, description and links are written by strangers.</summary>
public sealed class Token
{
    private Token(string address, string name, string symbol, string url)
    {
        Address = address;
        Name = name;
        Symbol = symbol;
        Url = url;
    }

    public string Address { get; private set; }
    public string Name { get; private set; }
    public string Symbol { get; private set; }
    public string? Description { get; private set; }
    public string? ImageUrl { get; private set; }
    public string Url { get; private set; }
    public string? ThemeHint { get; private set; }
    public DateTimeOffset? PairCreatedAt { get; private set; }
    public DateTimeOffset FirstSeenAt { get; private set; }

    /// <summary>When its market was last read, which is also when its latest snapshot was taken.</summary>
    public DateTimeOffset LastSeenAt { get; private set; }

    /// <summary>Ranks tokens. Zero once the market no longer lists the token.</summary>
    public decimal VolumeH24 { get; private set; }

    public static Token Discover(TokenCandidate candidate, TokenListing listing)
    {
        var token = new Token(candidate.Address, listing.Name, listing.Symbol, listing.Url)
        {
            FirstSeenAt = listing.Snapshot.TakenAt,
        };
        token.Update(listing);
        token.Enrich(candidate);
        return token;
    }

    /// <summary>
    /// Adds what a source knows and tells whether anything changed. The first theme hint stays:
    /// a token can sit in several trending themes, and following their order would make it hop around.
    /// </summary>
    public bool Enrich(TokenCandidate candidate)
    {
        var before = (Description, ImageUrl, ThemeHint);
        Description = candidate.Description ?? Description;
        ImageUrl ??= candidate.ImageUrl;
        ThemeHint ??= candidate.ThemeHint;
        return before != (Description, ImageUrl, ThemeHint);
    }

    public void Update(TokenListing listing)
    {
        Name = listing.Name;
        Symbol = listing.Symbol;
        Url = listing.Url;
        ImageUrl = listing.ImageUrl ?? ImageUrl;
        PairCreatedAt = listing.Snapshot.PairCreatedAt ?? PairCreatedAt;
        VolumeH24 = listing.Snapshot.VolumeH24;
        LastSeenAt = listing.Snapshot.TakenAt;
    }

    public void MarkUnlisted() => VolumeH24 = 0;
}
