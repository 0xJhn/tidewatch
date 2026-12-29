using TideWatch.Radar.Domain.Signals;

namespace TideWatch.Radar.Application;

public interface ISignalStore
{
    /// <summary>Signals with an outcome to grade. Changes to them are saved by <see cref="SaveAsync"/>.</summary>
    Task<IReadOnlyList<Signal>> GetDueAsync(DateTimeOffset at, CancellationToken cancellationToken);

    Task SaveAsync(CancellationToken cancellationToken);
}
