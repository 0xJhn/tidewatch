using System.Text.Json;
using System.Text.Json.Nodes;
using TideWatch.Discovery.Contracts;
using TideWatch.ServiceDefaults.Messaging;

namespace TideWatch.Discovery.Tests;

public class ContractTests
{
    [Fact]
    public void Token_observed_matches_the_shared_sample() => AssertMatches<TokenObserved>("token-observed");

    [Fact]
    public void Market_snapshots_taken_matches_the_shared_sample() =>
        AssertMatches<MarketSnapshotsTaken>("market-snapshots-taken");

    [Fact]
    public void Reads_the_agreed_coins()
    {
        var json = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "contracts", "coins-spotted.json"));
        var message = System.Text.Json.JsonSerializer.Deserialize<CoinsSpotted>(json, System.Text.Json.JsonSerializerOptions.Web)!;
        Assert.Equal(["https://images.example/coin.png", null], message.Coins.Select(c => c.ImageUrl));
    }

    private static void AssertMatches<T>(string name)
    {
        var sample = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "contracts", $"{name}.json"));
        var message = JsonSerializer.Deserialize<T>(sample, JsonSerializerOptions.Web);

        var written = JsonSerializer.Serialize(message, JsonSerializerOptions.Web);

        Assert.Equal($"tidewatch.{name}", MessagingExtensions.EventName(typeof(T)));
        Assert.Equal(Flatten(JsonNode.Parse(sample)), Flatten(JsonNode.Parse(written)));
    }

    /// <summary>Every value with its path. Times are compared as moments: "Z" and "+00:00" are the same.</summary>
    private static List<string> Flatten(JsonNode? node) => node switch
    {
        JsonObject o => [.. o.SelectMany(p => Flatten(p.Value).Select(v => $"{p.Key}.{v}"))],
        JsonArray a => [.. a.SelectMany((item, i) => Flatten(item).Select(v => $"{i}.{v}"))],
        JsonValue v when v.TryGetValue<DateTimeOffset>(out var time) => [$"{time:O}"],
        _ => [node?.ToJsonString() ?? "null"],
    };
}
