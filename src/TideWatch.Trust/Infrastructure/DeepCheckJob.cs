using TideWatch.Trust.Application.DeepChecks;

namespace TideWatch.Trust.Infrastructure;

public sealed class DeepCheckJob(
    IServiceScopeFactory scopes, DeepCheckOptions options, TimeProvider clock, ILogger<DeepCheckJob> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var idleDelay = options.RetryWhenIdle < options.DeepCheckInterval ? options.RetryWhenIdle : options.DeepCheckInterval;
        while (!stoppingToken.IsCancellationRequested)
        {
            var picked = await RunCycleAsync(stoppingToken);
            await Task.Delay(picked == 0 ? idleDelay : options.DeepCheckInterval, clock, stoppingToken);
        }
    }

    private async Task<int> RunCycleAsync(CancellationToken stoppingToken)
    {
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            return await scope.ServiceProvider.GetRequiredService<DeepCheckCycle>().RunAsync(stoppingToken);
        }
        catch (Exception exception) when (!stoppingToken.IsCancellationRequested)
        {
            logger.LogError(exception, "Deep check cycle failed");
            return 0;
        }
    }
}
