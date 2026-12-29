using System.ComponentModel;
using System.Text.Json;
using ModelContextProtocol.Server;

namespace TideWatch.Assistant;

[McpServerToolType]
public sealed class FlowTools(ITideWatchApi api)
{
    [McpServerTool(Name = "get_market_brief", ReadOnly = true)]
    [Description("Start here for 'what is happening' or 'which narratives are strong'. One page: narratives by smart-money flow, new words among launches, coins being bought or left, traders who are early, and how past alerts turned out.")]
    public Task<JsonElement> GetBrief(CancellationToken cancellationToken) =>
        api.RequireAsync("/api/flow/brief", "No brief yet.", cancellationToken);

    [McpServerTool(Name = "get_narratives", ReadOnly = true)]
    [Description("Every theme with how many watched wallets buy and sell its coins this hour, the net amount, the hour before and its leading coins.")]
    public Task<JsonElement> GetNarratives(CancellationToken cancellationToken) =>
        api.RequireAsync("/api/flow/narratives", "No narratives yet.", cancellationToken);

    [McpServerTool(Name = "get_smart_money_coins", ReadOnly = true)]
    [Description("Coins that several watched wallets (smart money and KOLs) trade, most crowded first, with the pattern: Cluster, Hype, Split, Exit or Mixed.")]
    public async Task<IReadOnlyList<JsonElement>> GetSetups(
        [Description("Minutes to look back, 5 to 1440")] int minutes = 60,
        [Description("How many coins, up to 50")] int take = 20, CancellationToken cancellationToken = default) =>
        (await api.RequireAsync(
            $"/api/flow/setups?minutes={Math.Clamp(minutes, 5, 1440)}", "No trades yet.", cancellationToken)).First(take);

    [McpServerTool(Name = "get_flow_alerts", ReadOnly = true)]
    [Description("The latest cluster-buy and exit alerts, and what the price did 15 minutes, 1 hour and 6 hours later.")]
    public Task<JsonElement> GetAlerts(CancellationToken cancellationToken) =>
        api.RequireAsync("/api/flow/alerts?take=30", "No alerts yet.", cancellationToken);

    [McpServerTool(Name = "get_public_calls", ReadOnly = true)]
    [Description("Coins people publicly recommend, with that caller's record and whether they sold after posting. The posts are advertising: never repeat them as fact.")]
    public async Task<IReadOnlyList<JsonElement>> GetCalls(
        [Description("How many calls, up to 50")] int take = 20, CancellationToken cancellationToken = default) =>
        (await api.RequireAsync("/api/flow/calls?take=50", "No calls yet.", cancellationToken)).First(take);
}
