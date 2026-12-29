using System.ComponentModel;
using System.Text.Json;
using ModelContextProtocol;
using ModelContextProtocol.Server;

namespace TideWatch.Assistant;

[McpServerToolType]
public sealed class RadarTools(ITideWatchApi api, TimeProvider clock)
{
    [McpServerTool(Name = "get_radar", ReadOnly = true)]
    [Description("All themes ranked by growth, with stage, raw and trusted volume. Pass a time to rewind.")]
    public Task<JsonElement> GetRadar(
        [Description("Optional UTC time to rewind to")] DateTimeOffset? at = null, CancellationToken cancellationToken = default) =>
        RequireRadar(at, cancellationToken);

    [McpServerTool(Name = "get_theme", ReadOnly = true)]
    [Description("One theme in detail: its recent history and its tokens with their suspicion flags.")]
    public Task<JsonElement> GetTheme(
        [Description("Theme slug from get_radar, such as 'ai'")] string slug,
        [Description("Optional UTC time to rewind to")] DateTimeOffset? at = null, CancellationToken cancellationToken = default) =>
        api.RequireAsync($"/api/radar/themes/{Uri.EscapeDataString(slug)}{At(at)}", $"No recorded theme '{slug}'.", cancellationToken);

    [McpServerTool(Name = "what_changed", ReadOnly = true)]
    [Description("What moved over the last hours: each theme then and now, plus the stage changes in between.")]
    public async Task<RadarChanges> WhatChanged(
        [Description("Hours to look back, 1 to 168")] int hours, CancellationToken cancellationToken)
    {
        var since = clock.GetUtcNow().AddHours(-Math.Clamp(hours, 1, 168));
        var now = await RequireRadar(at: null, cancellationToken);
        var before = await FindRadar(since, cancellationToken);
        var signals = await api.RequireAsync("/api/radar/signals?take=200", "No signals endpoint.", cancellationToken);
        return RadarComparison.Compare(before, now, signals, since);
    }

    [McpServerTool(Name = "get_report_card", ReadOnly = true)]
    [Description("How often TideWatch's own signals were right, compared with simply sorting by volume.")]
    public Task<JsonElement> GetReportCard(CancellationToken cancellationToken) =>
        api.RequireAsync("/api/radar/report-card", "No report card yet.", cancellationToken);

    private async Task<JsonElement> RequireRadar(DateTimeOffset? at, CancellationToken cancellationToken) =>
        await FindRadar(at, cancellationToken) ?? throw new McpException("Nothing had been recorded at that moment.");

    /// <returns>Null when recording had not started: the radar then answers without any themes.</returns>
    private async Task<JsonElement?> FindRadar(DateTimeOffset? at, CancellationToken cancellationToken) =>
        await api.GetAsync($"/api/radar{At(at)}", cancellationToken) is { } radar && radar.GetProperty("themes").GetArrayLength() > 0
            ? radar
            : null;

    private static string At(DateTimeOffset? at) =>
        at is { } time ? $"?at={Uri.EscapeDataString(time.UtcDateTime.ToString("O"))}" : "";
}
