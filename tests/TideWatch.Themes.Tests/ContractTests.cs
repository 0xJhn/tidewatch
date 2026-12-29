using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using TideWatch.ServiceDefaults.Messaging;
using TideWatch.Themes.Contracts;
using TideWatch.Themes.Domain;

namespace TideWatch.Themes.Tests;

public class ContractTests
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    [Fact]
    public void Reads_the_shared_token_observed_sample()
    {
        var observed = JsonSerializer.Deserialize<TokenObserved>(Sample("token-observed"), Json);

        Assert.Equal(
            new TokenObserved(
                "CzLSujWBLFsSjncfkh59rUFqvafWcY5tzedWJSuypump", "Goatseus Maximus", "GOAT", "The first AI-born meme.",
                "ai", new DateTimeOffset(2026, 12, 29, 12, 0, 0, TimeSpan.Zero)),
            observed);
        Assert.Equal("tidewatch.token-observed", MessagingExtensions.EventName(typeof(TokenObserved)));
    }

    [Fact]
    public void Writes_the_shared_theme_assigned_sample()
    {
        var assigned = new ThemeAssigned(
            "CzLSujWBLFsSjncfkh59rUFqvafWcY5tzedWJSuypump", "ai", "AI agents", "🤖", AssignmentMethod.Keyword,
            new DateTimeOffset(2026, 12, 29, 12, 0, 1, TimeSpan.Zero));

        Assert.Equal(assigned, JsonSerializer.Deserialize<ThemeAssigned>(Sample("theme-assigned"), Json));
        Assert.Equal(
            JsonNode.Parse(Sample("theme-assigned"))!.AsObject().Select(p => p.Key).Order(),
            JsonSerializer.SerializeToNode(assigned, Json)!.AsObject().Select(p => p.Key).Order());
        Assert.Equal("tidewatch.theme-assigned", MessagingExtensions.EventName(typeof(ThemeAssigned)));
    }

    [Fact]
    public void The_method_is_a_string_whatever_the_serializer_settings() =>
        Assert.Equal("\"SourceHint\"", JsonSerializer.Serialize(AssignmentMethod.SourceHint));

    private static string Sample(string name) =>
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "contracts", $"{name}.json"));
}
