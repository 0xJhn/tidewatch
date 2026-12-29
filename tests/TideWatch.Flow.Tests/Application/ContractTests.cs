using System.Text.Json;
using System.Text.Json.Nodes;
using TideWatch.Flow.Contracts;

namespace TideWatch.Flow.Tests.Application;

public class ContractTests
{
    [Fact]
    public void Reads_the_agreed_theme()
    {
        var message = JsonSerializer.Deserialize<ThemeAssigned>(Contract("theme-assigned"), JsonSerializerOptions.Web)!;
        Assert.Equal(("ai", "AI agents"), (message.ThemeSlug, message.ThemeName));
    }

    [Fact]
    public void Writes_the_agreed_coins()
    {
        var message = new CoinsSpotted(
            [
                new("CzLSujWBLFsSjncfkh59rUFqvafWcY5tzedWJSuypump", "https://images.example/coin.png", true),
                new("9Tb2ohu5P16BpBarqd3N27WnkF51Ukfs8Z1GzzLDxVZW", null, null),
            ],
            new DateTimeOffset(2026, 12, 29, 12, 0, 0, TimeSpan.Zero));
        var written = JsonSerializer.SerializeToNode(message, JsonSerializerOptions.Web)!;
        var agreed = JsonNode.Parse(Contract("coins-spotted"))!;
        // The same moment, written as +00:00 instead of Z.
        Assert.Equal(agreed["spottedAt"]!.GetValue<DateTimeOffset>(), written["spottedAt"]!.GetValue<DateTimeOffset>());
        agreed["spottedAt"] = written["spottedAt"]!.DeepClone();
        Assert.True(JsonNode.DeepEquals(agreed, written), written.ToJsonString());
    }

    private static string Contract(string name) =>
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "contracts", $"{name}.json"));
}
