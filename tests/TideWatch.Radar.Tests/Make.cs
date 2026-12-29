using TideWatch.Radar.Domain.Themes;
using TideWatch.Radar.Domain.Tokens;

namespace TideWatch.Radar.Tests;

/// <summary>Short ways to make test data around <see cref="FakeClock.Start"/>.</summary>
internal static class Make
{
    public static MarketChange Market(
        string address, double volumeH1 = 100, double volumeH24 = 2400, double price = 1, double? changeH1 = 1,
        double? ageHours = 100, DateTimeOffset? at = null)
    {
        var takenAt = at ?? FakeClock.Start;
        return new(address, price, 5000, 90000, volumeH1, volumeH24, changeH1, 2,
            ageHours is { } age ? takenAt.AddHours(-age) : null, takenAt);
    }

    public static ThemeChange Theme(string address, string slug = "ai", string? name = null, DateTimeOffset? at = null) =>
        new(address, slug, name ?? $"Theme {slug}", "🤖", at ?? FakeClock.Start);

    public static TrustChange Trust(string address, double share, DateTimeOffset? at = null) => new(
        address,
        share switch { 1 => Suspicion.Low, 0.5 => Suspicion.Medium, _ => Suspicion.High },
        share,
        [new TrustFlag("repeat-traders", "Few wallets, many trades", "9 trades per trader")],
        at ?? FakeClock.Start);

    public static ProfileChange Profile(string address, string name = "Coin", DateTimeOffset? at = null) =>
        new(address, name, "C", null, $"https://example.test/{address}", null, at ?? FakeClock.Start);

    public static TrackedToken Token(
        double volumeH1, double volumeH24, double? ageHours = 100, double? changeH1 = 1, double share = 1)
    {
        var token = new TrackedToken(Guid.NewGuid().ToString());
        token.Apply(Market(token.Address, volumeH1, volumeH24, changeH1: changeH1, ageHours: ageHours));
        token.Apply(Trust(token.Address, share));
        return token;
    }

    public static ThemeMarket ThemeMarket(params TrackedToken[] tokens) => new(FakeClock.Start, tokens, []);
}
