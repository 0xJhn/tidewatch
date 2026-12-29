using TideWatch.Discovery.Domain;

namespace TideWatch.Discovery.Tests.Fakes;

public static class Sample
{
    /// <summary>A valid Solana address that is different for each number.</summary>
    public static string Address(int number) =>
        "So" + new string([.. number.ToString("D6").Select(digit => (char)('a' + digit - '0'))]).PadRight(40, 'x');

    public static IReadOnlyList<TokenCandidate> Candidates(int from, int count) =>
        [.. Enumerable.Range(from, count).Select(n => new TokenCandidate(Address(n)))];

    public static TokenListing Listing(
        string address, DateTimeOffset at, decimal volume = 100, decimal? liquidity = 1000) =>
        new("Name", "SYM", $"https://dexscreener.com/solana/{address}", null, new MarketSnapshot
        {
            TokenAddress = address,
            TakenAt = at,
            PriceUsd = 1,
            VolumeH24 = volume,
            LiquidityUsd = liquidity,
        });

    public static Token Token(int number, DateTimeOffset firstSeen, decimal volume = 100) =>
        Domain.Token.Discover(new TokenCandidate(Address(number)), Listing(Address(number), firstSeen, volume));
}
