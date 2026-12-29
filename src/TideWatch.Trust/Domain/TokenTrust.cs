namespace TideWatch.Trust.Domain;

/// <summary>One token: the evidence collected so far and the score it led to.</summary>
public sealed class TokenTrust(string tokenAddress)
{
    public string TokenAddress { get; private set; } = tokenAddress;
    public MarketActivity? Market { get; private set; }
    public TraderStats? Traders { get; private set; }
    public InsiderStats? Insiders { get; private set; }
    public WashReport? Wash { get; private set; }

    public Suspicion Suspicion { get; private set; }
    public IReadOnlyList<Flag> Flags { get; private set; } = [];
    public int TotalWeight { get; private set; }
    public DateTimeOffset ScoredAt { get; private set; }
    public DateTimeOffset? PublishedAt { get; private set; }

    /// <summary>Goes up with every score, so two writers cannot silently overwrite each other.</summary>
    public int Version { get; private set; }

    /// <summary>False when this is a repeat or older than what we have: events can arrive twice or out of order.</summary>
    public bool TryUpdateMarket(MarketActivity market)
    {
        if (Market is not null && market.TakenAt <= Market.TakenAt)
        {
            return false;
        }

        Market = market;
        return true;
    }

    public void Attach(TraderStats traders) => Traders = traders;

    public void Attach(InsiderStats insiders) => Insiders = insiders;

    public void Attach(WashReport wash) => Wash = wash;

    /// <summary>Scores the token again and says whether others should be told.</summary>
    public bool Rescore(TrustAssessor assessor, RescoreRules rules, DateTimeOffset now)
    {
        if (Market is null)
        {
            return false;
        }

        ForgetEvidenceFrom(before: now - rules.EvidenceLifetime);
        var verdict = assessor.Assess(new Evidence(Market, Traders, Insiders, Wash));
        var isNews = PublishedAt is null
                     || PublishedAt <= now - rules.RepublishAfter
                     || verdict.Suspicion != Suspicion
                     || !verdict.Flags.Select(f => f.Code).SequenceEqual(Flags.Select(f => f.Code));

        Suspicion = verdict.Suspicion;
        Flags = verdict.Flags;
        TotalWeight = verdict.Flags.Sum(f => f.Weight);
        ScoredAt = now;
        PublishedAt = isNews ? now : PublishedAt;
        Version++;
        return isNews;
    }

    private void ForgetEvidenceFrom(DateTimeOffset before)
    {
        Traders = Traders?.CheckedAt <= before ? null : Traders;
        Insiders = Insiders?.CheckedAt <= before ? null : Insiders;
        Wash = Wash?.CheckedAt <= before ? null : Wash;
    }
}

/// <summary>Bound to the "Trust:Rescore" configuration section.</summary>
public sealed class RescoreRules
{
    /// <summary>How long a deep check counts. Snapshots in between never wipe it out.</summary>
    public TimeSpan EvidenceLifetime { get; init; } = TimeSpan.FromHours(1);

    /// <summary>Unchanged scores are repeated this often, so a consumer that lost its memory recovers.</summary>
    public TimeSpan RepublishAfter { get; init; } = TimeSpan.FromMinutes(5);
}
