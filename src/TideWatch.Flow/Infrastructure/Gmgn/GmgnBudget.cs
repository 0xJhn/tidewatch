namespace TideWatch.Flow.Infrastructure.Gmgn;

/// <summary>
/// GMGN counts units instead of calls: a route costs 1 to 5, and the plan refills some every second.
/// Requests go out one at a time, because two sent apart can still arrive together. After each answer GMGN
/// tells what is left. That number is used from then on, so a bigger plan or a key shared with another
/// program needs no setting.
/// </summary>
public sealed class GmgnBudget(TimeProvider clock) : IDisposable
{
    private const int FreePlan = 5;
    private const int MostWaiting = 60;
    /// <summary>Counts on a little less than the plan gives, so rounding never costs a ban.</summary>
    private const double Caution = 0.8;

    private readonly SemaphoreSlim _turn = new(1, 1);
    private int _waiting;
    private int _limit = FreePlan;
    private double _left = FreePlan;
    private DateTimeOffset _asOf = clock.GetUtcNow();

    /// <summary>Waits until it's this request's turn and there are enough units. Dispose it when the answer is in.</summary>
    public async Task<Turn> TakeTurnAsync(int units, CancellationToken cancellationToken)
    {
        if (units > _limit)
        {
            throw new GmgnException(GmgnProblem.PlanTooSmall, $"This needs {units} units at once, but the plan allows {_limit}.");
        }

        if (Interlocked.Increment(ref _waiting) > MostWaiting)
        {
            Interlocked.Decrement(ref _waiting);
            throw new GmgnException(GmgnProblem.Unavailable, "Too many GMGN requests are already waiting. Try again in a minute.");
        }

        try
        {
            await _turn.WaitAsync(cancellationToken);
        }
        finally
        {
            Interlocked.Decrement(ref _waiting);
        }

        try
        {
            var missing = units - Available();
            if (missing > 0)
            {
                await Task.Delay(TimeSpan.FromSeconds(missing / RefillPerSecond), clock, cancellationToken);
            }

            Settle(Math.Max(0, Available() - units));
            return new Turn(this);
        }
        catch
        {
            _turn.Release();
            throw;
        }
    }

    public void Dispose() => _turn.Dispose();

    private double RefillPerSecond => _limit * Caution;

    private double Available() => Math.Min(_limit, _left + (clock.GetUtcNow() - _asOf).TotalSeconds * RefillPerSecond);

    private void Settle(double left) => (_left, _asOf) = (left, clock.GetUtcNow());

    public sealed class Turn(GmgnBudget budget) : IDisposable
    {
        /// <summary>GMGN's own count beats ours.</summary>
        public void Learn(int? limit, int? remaining)
        {
            budget._limit = limit is > 0 ? limit.Value : budget._limit;
            // Without a number, the refill only starts counting now: we don't know when the request arrived.
            budget.Settle(remaining is >= 0 ? remaining.Value : budget._left);
        }

        public void Dispose() => budget._turn.Release();
    }
}
