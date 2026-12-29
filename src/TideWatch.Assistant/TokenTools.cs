using System.ComponentModel;
using System.Text.Json;
using ModelContextProtocol.Server;

namespace TideWatch.Assistant;

public sealed record TokenCheck(JsonElement Token, JsonElement? Trust);

[McpServerToolType]
public sealed class TokenTools(ITideWatchApi api)
{
    [McpServerTool(Name = "search_tokens", ReadOnly = true)]
    [Description("Find tracked tokens by name, symbol or address.")]
    public Task<JsonElement> Search(
        [Description("Text to look for")] string text, CancellationToken cancellationToken) =>
        api.RequireAsync(
            $"/api/tokens?take=20&search={Uri.EscapeDataString(text)}", "The token list is not available.", cancellationToken);

    [McpServerTool(Name = "check_token", ReadOnly = true)]
    [Description("One tracked token: why its volume does or doesn't look real. For everything else about a coin, use check_coin.")]
    public async Task<TokenCheck> Check(
        [Description("Token address from search_tokens or get_theme")] string address, CancellationToken cancellationToken)
    {
        var id = Uri.EscapeDataString(address);
        var token = await api.RequireAsync($"/api/tokens/{id}", "TideWatch doesn't track that token.", cancellationToken);
        return new(token, await api.GetAsync($"/api/trust/{id}", cancellationToken));
    }
}
