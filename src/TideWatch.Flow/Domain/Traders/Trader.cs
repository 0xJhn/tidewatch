using TideWatch.Flow.Domain.Trades;

namespace TideWatch.Flow.Domain.Traders;

public sealed record TraderIdentity(string Wallet, WalletKind Kind, string? Name, string? XHandle, string? AvatarUrl);

/// <summary>GMGN's figures for one wallet over the last 7 days. The win rate only counts positions that were sold.</summary>
public sealed record TraderStats(
    decimal? ProfitUsd,
    decimal? ProfitShare,
    decimal? WinRate,
    int Coins,
    int BigWins,
    int BigLosses,
    int Buys,
    int Sells,
    int? HoldSeconds,
    DateTimeOffset CheckedAt);

/// <summary>A watched wallet: who it is, and how it has been doing.</summary>
public sealed class Trader(string wallet)
{
    public string Wallet { get; private set; } = wallet;
    public WalletKind Kind { get; private set; }
    public string? Name { get; private set; }
    public string? XHandle { get; private set; }
    public string? AvatarUrl { get; private set; }
    public DateTimeOffset LastTradeAt { get; private set; }
    public TraderStats? Stats { get; private set; }

    /// <summary>When the figures were last asked for, also if there was no answer. Keeps one odd wallet from blocking the rest.</summary>
    public DateTimeOffset? AskedAt { get; private set; }

    public void Seen(TraderIdentity identity, DateTimeOffset at)
    {
        Kind = identity.Kind;
        Name = identity.Name ?? Name;
        XHandle = identity.XHandle ?? XHandle;
        AvatarUrl = identity.AvatarUrl ?? AvatarUrl;
        LastTradeAt = at > LastTradeAt ? at : LastTradeAt;
    }

    public void Measured(TraderStats? stats, DateTimeOffset at)
    {
        Stats = stats ?? Stats;
        AskedAt = at;
    }
}
