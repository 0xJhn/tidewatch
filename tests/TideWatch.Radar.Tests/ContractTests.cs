using System.Text.Json;
using TideWatch.Radar.Contracts;
using TideWatch.Radar.Domain.Tokens;
using TideWatch.ServiceDefaults.Messaging;

namespace TideWatch.Radar.Tests;

public class ContractTests
{
    private const string Address = "CzLSujWBLFsSjncfkh59rUFqvafWcY5tzedWJSuypump";

    [Fact]
    public void Reads_token_observed() => Assert.Equal(
        new TokenObserved(
            Address, "Goatseus Maximus", "GOAT", "https://cdn.dexscreener.com/example.png",
            "https://dexscreener.com/solana/9tb2ohu5p16bpbarqd3n27wnkf51ukfs8z1gzzldxvzw",
            DateTimeOffset.Parse("2024-10-10T21:19:04Z"), FakeClock.Start),
        Read<TokenObserved>("token-observed"));

    [Fact]
    public void Reads_market_snapshots_taken()
    {
        var message = Read<MarketSnapshotsTaken>("market-snapshots-taken");

        Assert.Equal(FakeClock.Start, message.TakenAt);
        Assert.Equal(
            new MarketSnapshot(
                Address, 0.009862, 929742.73, 9862213, 2185.09, 30040.44, 0.8, 1.46,
                DateTimeOffset.Parse("2024-10-10T21:19:04Z")),
            Assert.Single(message.Snapshots));
    }

    [Fact]
    public void Reads_theme_assigned() => Assert.Equal(
        new ThemeAssigned(Address, "ai", "AI agents", "🤖", FakeClock.Start.AddSeconds(1)),
        Read<ThemeAssigned>("theme-assigned"));

    [Fact]
    public void Reads_trust_scored()
    {
        var message = Read<TrustScored>("trust-scored");

        Assert.Equal((Address, Suspicion.Medium, 0.5, FakeClock.Start.AddSeconds(5)),
            (message.TokenAddress, message.Suspicion, message.TrustedShare, message.ScoredAt));
        Assert.Equal(
            new TrustFlag("repeat-traders", "Few wallets, many trades", "9.2 trades per trader in the last hour"),
            Assert.Single(message.Flags));
    }

    private static T Read<T>(string name)
    {
        Assert.Equal($"tidewatch.{name}", MessagingExtensions.EventName(typeof(T)));
        var json = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "contracts", $"{name}.json"));
        return JsonSerializer.Deserialize<T>(json, JsonSerializerOptions.Web)!;
    }
}
