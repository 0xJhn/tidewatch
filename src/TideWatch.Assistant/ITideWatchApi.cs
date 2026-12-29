using System.Net;
using System.Text.Json;
using ModelContextProtocol;

namespace TideWatch.Assistant;

/// <summary>Reads TideWatch's public API. There is deliberately no way to write.</summary>
public interface ITideWatchApi
{
    /// <returns>The JSON body, or null when it doesn't exist.</returns>
    /// <exception cref="McpException">A service explained why it can't answer.</exception>
    Task<JsonElement?> GetAsync(string path, CancellationToken cancellationToken);
}

public sealed class GatewayApi(HttpClient http) : ITideWatchApi
{
    public async Task<JsonElement?> GetAsync(string path, CancellationToken cancellationToken)
    {
        using var response = await http.GetAsync(path, cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        await ThrowIfExplainedAsync(response, cancellationToken);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken);
    }

    /// <summary>Passes on what a service says itself, such as that the GMGN key is missing.</summary>
    private static async Task ThrowIfExplainedAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        if (response.IsSuccessStatusCode || response.Content.Headers.ContentType?.MediaType != "application/problem+json")
        {
            return;
        }

        var problem = await response.Content.ReadFromJsonAsync<HttpValidationProblemDetails>(cancellationToken);
        var reasons = problem?.Errors.SelectMany(field => field.Value) ?? [];
        throw new McpException(string.Join(' ', new[] { problem?.Title, problem?.Detail }.Concat(reasons).Where(text => !string.IsNullOrEmpty(text))));
    }
}
