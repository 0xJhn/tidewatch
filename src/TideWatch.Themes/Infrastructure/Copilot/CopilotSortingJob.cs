using TideWatch.Themes.Application.Copilot;

namespace TideWatch.Themes.Infrastructure.Copilot;

/// <summary>Regularly lets Copilot look at tokens that nothing else could place.</summary>
public sealed class CopilotSortingJob(
    ICopilotChat chat,
    CopilotThemeClassifier classifier,
    ConflictRetry retry,
    CopilotHealth health,
    TimeProvider clock,
    ILogger<CopilotSortingJob> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(5);

    public async Task RunOnceAsync(CancellationToken cancellationToken)
    {
        try
        {
            await chat.EnsureReadyAsync(cancellationToken);
            health.Available();
        }
        catch (CopilotUnavailableException e)
        {
            logger.LogWarning(e, "Copilot is unavailable");
            health.Unavailable(e.Message);
            return;
        }

        try
        {
            var batch = await retry.RunAsync<CopilotBatches, CopilotBatch?>(b => b.ReserveAsync(cancellationToken));
            if (batch is null)
            {
                return;
            }

            var answers = await classifier.ClassifyAsync(batch.Tokens, batch.Themes, cancellationToken);
            await retry.RunAsync<CopilotBatches>(b => b.ApplyAsync(answers, cancellationToken));
            health.PromptSucceeded();
        }
        catch (Exception e) when (e is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning(e, "Copilot could not sort a batch of tokens");
            health.PromptFailed($"The last Copilot prompt failed: {e.Message}");
        }
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval, clock);
        do
        {
            await RunOnceAsync(stoppingToken);
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
