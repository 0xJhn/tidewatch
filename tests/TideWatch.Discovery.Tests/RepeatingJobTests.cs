using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using TideWatch.ServiceDefaults.Jobs;
using TideWatch.Discovery.Tests.Fakes;

namespace TideWatch.Discovery.Tests;

public class RepeatingJobTests
{
    [Fact]
    public async Task It_runs_at_once_and_again_after_a_failure()
    {
        var clock = new FakeClock();
        var runs = new SemaphoreSlim(0);
        await using var services = new ServiceCollection().BuildServiceProvider();
        using var job = new RepeatingJob(
            "test", TimeSpan.FromMinutes(1),
            (_, _) =>
            {
                runs.Release();
                throw new InvalidOperationException("run failed");
            },
            services.GetRequiredService<IServiceScopeFactory>(), clock, NullLogger<RepeatingJob>.Instance);

        await job.StartAsync(default);
        Assert.True(await runs.WaitAsync(TimeSpan.FromSeconds(10)));
        clock.FireTimers();
        Assert.True(await runs.WaitAsync(TimeSpan.FromSeconds(10)));

        await job.StopAsync(default);
    }
}
