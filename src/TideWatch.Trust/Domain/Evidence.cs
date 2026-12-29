namespace TideWatch.Trust.Domain;

/// <summary>Everything known about one token's trading when it is judged. Null means "not known".</summary>
public sealed record Evidence(MarketActivity Market, TraderStats? Traders = null, InsiderStats? Insiders = null, WashReport? Wash = null);

/// <summary>The last hour of trading, from a market snapshot.</summary>
public sealed record MarketActivity(
    DateTimeOffset TakenAt,
    string? PoolAddress,
    decimal VolumeH1,
    decimal? LiquidityUsd,
    int BuysH1,
    int SellsH1,
    decimal? PriceChangeH1);

/// <summary>Evidence from a detailed source that knows which token field it belongs to.</summary>
public interface IDeepEvidence
{
    void AttachTo(TokenTrust token);
}

public sealed record TraderStats(int TradesH1, int UniqueTradersH1, DateTimeOffset CheckedAt) : IDeepEvidence
{
    public void AttachTo(TokenTrust token) => token.Attach(this);
}

/// <summary>Wallets linked to each other by early transfers. Null counts mean the source had no answer.</summary>
public sealed record InsiderStats(int? LinkedWallets, int? TotalHolders, DateTimeOffset CheckedAt) : IDeepEvidence
{
    public void AttachTo(TokenTrust token) => token.Attach(this);
}

/// <summary>Whether GMGN, which watches single wallets, says the volume is faked.</summary>
public sealed record WashReport(bool IsWashTraded, DateTimeOffset CheckedAt) : IDeepEvidence
{
    public void AttachTo(TokenTrust token) => token.Attach(this);
}
