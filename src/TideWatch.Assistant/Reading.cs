using System.Text.Json;
using ModelContextProtocol;

namespace TideWatch.Assistant;

internal static class Reading
{
    private const int Most = 50;

    public static async Task<JsonElement> RequireAsync(
        this ITideWatchApi api, string path, string missing, CancellationToken cancellationToken) =>
        await api.GetAsync(path, cancellationToken) ?? throw new McpException(missing);

    /// <summary>Only the first rows, because a chat has limited room.</summary>
    public static IReadOnlyList<JsonElement> First(this JsonElement list, int count) =>
        [.. list.EnumerateArray().Take(Math.Clamp(count, 1, Most))];
}
