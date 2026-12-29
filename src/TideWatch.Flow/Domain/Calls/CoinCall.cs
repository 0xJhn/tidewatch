namespace TideWatch.Flow.Domain.Calls;

/// <summary>Someone publicly recommended a coin. The text is theirs, not ours.</summary>
/// <param name="PeakMultiple">The highest price since the call compared with the price at the call. 2 means it doubled at some point.</param>
/// <param name="ChangeNow">The price now compared with the price at the call, in percent.</param>
public sealed record CoinCall(
    string Id, DateTimeOffset At, string Wallet, string Caller, string? XHandle, string? AvatarUrl, int Followers, bool IsKol,
    string CoinAddress, string Symbol, string? LogoUrl, string? Text,
    decimal? MarketCapAtCallUsd, decimal? MarketCapUsd, decimal? PeakMultiple, decimal? ChangeNow, decimal? HoldingUsd, bool HasSold);

/// <summary>How a caller's recent calls turned out, as far as TideWatch saw them.</summary>
public sealed record CallerRecord(int Calls, decimal? MedianPeak, decimal? MedianChangeNow, int Doubled, int SoldAfterCalling)
{
    public static IReadOnlyDictionary<string, CallerRecord> From(IEnumerable<CoinCall> calls) =>
        calls.GroupBy(c => c.Wallet).ToDictionary(c => c.Key, c => new CallerRecord(
            c.Count(),
            Middle.Of(c.Select(x => x.PeakMultiple)),
            Middle.Of(c.Select(x => x.ChangeNow)),
            c.Count(x => x.PeakMultiple >= 2),
            c.Count(x => x.HasSold)));
}
