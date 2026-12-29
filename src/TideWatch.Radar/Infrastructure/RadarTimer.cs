using Microsoft.Extensions.Options;
using TideWatch.Radar.Application;

namespace TideWatch.Radar.Infrastructure;

public sealed class RadarTimer(
    IServiceScopeFactory scopes, TimeProvider clock, IOptions<RadarOptions> options, ILogger<RadarTimer> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(options.Value.SnapshotInterval, clock);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<RadarCycle>().RunAsync(stoppingToken);
            }
            catch (Exception e) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogError(e, "This turn of the radar failed. The next one tries again.");
            }
        }
    }
}
