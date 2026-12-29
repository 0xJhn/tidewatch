using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace TideWatch.ServiceDefaults.Jobs;

/// <summary>Runs work right away and then on an interval, in its own scope. A failed run waits for the next one.</summary>
public sealed class RepeatingJob(
    string name,
    TimeSpan interval,
    Func<IServiceProvider, CancellationToken, Task> run,
    IServiceScopeFactory scopes,
    TimeProvider clock,
    ILogger<RepeatingJob> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(interval, clock);
        do
        {
            await RunOnceAsync(stoppingToken);
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private async Task RunOnceAsync(CancellationToken stoppingToken)
    {
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            await run(scope.ServiceProvider, stoppingToken);
            logger.LogInformation("{Job} finished", name);
        }
        catch (Exception exception) when (!stoppingToken.IsCancellationRequested)
        {
            logger.LogError(exception, "{Job} failed and will run again in {Interval}", name, interval);
        }
    }
}

public static class RepeatingJobExtensions
{
    public static IServiceCollection AddRepeatingJob(
        this IServiceCollection services,
        string name,
        TimeSpan interval,
        Func<IServiceProvider, CancellationToken, Task> run) =>
        // Not AddHostedService: that would keep only the first job of this type.
        services.AddSingleton<IHostedService>(provider =>
            ActivatorUtilities.CreateInstance<RepeatingJob>(provider, name, interval, run));
}
