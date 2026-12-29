using System.Text.Json;
using System.Text.Json.Nodes;
using TideWatch.Trust.Contracts;
using TideWatch.Trust.Domain;

namespace TideWatch.Trust.Tests.Application;

public class ContractTests
{
    [Fact]
    public void Reads_the_agreed_market_snapshots()
    {
        var message = JsonSerializer.Deserialize<MarketSnapshotsTaken>(
            Contract("market-snapshots-taken"), JsonSerializerOptions.Web)!;

        Assert.Equal(new DateTimeOffset(2026, 12, 29, 12, 0, 0, TimeSpan.Zero), message.TakenAt);
        Assert.Equal(
            new MarketSnapshot(
                "CzLSujWBLFsSjncfkh59rUFqvafWcY5tzedWJSuypump", "9Tb2ohu5P16BpBarqd3N27WnkF51Ukfs8Z1GzzLDxVZW",
                929742.73m, 2185.09m, 12, 13, 0.8m),
            Assert.Single(message.Snapshots));
    }

    [Fact]
    public void Reads_the_agreed_coins()
    {
        var message = JsonSerializer.Deserialize<CoinsSpotted>(Contract("coins-spotted"), JsonSerializerOptions.Web)!;
        Assert.Equal([true, null], message.Coins.Select(c => c.IsWashTraded));
    }

    [Fact]
    public void Writes_the_agreed_trust_score()
    {
        var message = new TrustScored(
            "CzLSujWBLFsSjncfkh59rUFqvafWcY5tzedWJSuypump", Suspicion.Medium, 0.5m,
            [new TrustFlag("repeat-traders", "Few wallets, many trades", "9.2 trades per trader in the last hour")],
            new DateTimeOffset(2026, 12, 29, 12, 0, 5, TimeSpan.Zero));

        var written = JsonSerializer.SerializeToNode(message, JsonSerializerOptions.Web)!;
        var agreed = JsonNode.Parse(Contract("trust-scored"))!;
        // The same moment, written as +00:00 instead of Z.
        Assert.Equal(agreed["scoredAt"]!.GetValue<DateTimeOffset>(), written["scoredAt"]!.GetValue<DateTimeOffset>());
        agreed["scoredAt"] = written["scoredAt"]!.DeepClone();
        Assert.True(JsonNode.DeepEquals(agreed, written), written.ToJsonString());
    }

    private static string Contract(string name) =>
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "contracts", $"{name}.json"));
}
