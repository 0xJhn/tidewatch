namespace TideWatch.Radar.Application.Commands;

public sealed record GradeSignals(DateTimeOffset At);

/// <summary>Compares old signals with what prices did since.</summary>
public sealed class GradeSignalsHandler(ISignalStore signals, ITokenStore tokens)
{
    public async Task ExecuteAsync(GradeSignals command, CancellationToken cancellationToken)
    {
        var due = await signals.GetDueAsync(command.At, cancellationToken);
        if (due.Count == 0)
        {
            return;
        }

        var fresh = await tokens.GetFreshAsync(command.At, cancellationToken);
        var prices = fresh.Where(t => t.PriceUsd > 0).ToDictionary(t => t.Address, t => t.PriceUsd);
        foreach (var signal in due)
        {
            signal.Grade(command.At, prices);
        }

        await signals.SaveAsync(cancellationToken);
    }
}
