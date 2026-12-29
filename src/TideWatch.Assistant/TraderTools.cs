using System.ComponentModel;
using System.Text.Json;
using ModelContextProtocol.Server;

namespace TideWatch.Assistant;

[McpServerToolType]
public sealed class TraderTools(ITideWatchApi api)
{
    [McpServerTool(Name = "list_traders", ReadOnly = true)]
    [Description("Smart money and KOLs of the last 24 hours, whoever bought before the others most often first, with 7-day results and whether they can realistically be copied.")]
    public async Task<IReadOnlyList<JsonElement>> List(
        [Description("How many traders, up to 50")] int take = 20, CancellationToken cancellationToken = default) =>
        (await api.RequireAsync("/api/traders", "No traders yet.", cancellationToken)).First(take);

    [McpServerTool(Name = "get_trader", ReadOnly = true)]
    [Description("One wallet: 7-day results, checks on copying it, and the trades TideWatch saw.")]
    public Task<JsonElement> Get(
        [Description("Wallet address")] string wallet, CancellationToken cancellationToken) =>
        api.RequireAsync($"/api/traders/{Uri.EscapeDataString(wallet)}", "Nothing known about that wallet.", cancellationToken);
}
