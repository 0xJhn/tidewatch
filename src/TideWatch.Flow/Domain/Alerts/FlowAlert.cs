using TideWatch.Flow.Domain.Trades;

namespace TideWatch.Flow.Domain.Alerts;

/// <summary>How the price did after an alert. The control is a random trending coin from the same moment.</summary>
public sealed record AlertOutcome(int HorizonMinutes, decimal? Change, decimal? Peak, decimal? ControlChange, bool? WasRight);

/// <summary>A coin entered a new situation. Kept, so TideWatch can check afterwards whether it meant anything.</summary>
public sealed class FlowAlert(
    Guid id, DateTimeOffset at, string coinAddress, string symbol, string? logoUrl, FlowState state, string reason,
    decimal priceUsd, decimal? marketCapUsd, string? controlAddress)
{
    /// <summary>The moments at which an alert is graded, in minutes.</summary>
    public static readonly IReadOnlyList<int> Horizons = [15, 60, 360];

    public Guid Id { get; private set; } = id;
    public DateTimeOffset At { get; private set; } = at;
    public string CoinAddress { get; private set; } = coinAddress;
    public string Symbol { get; private set; } = symbol;
    public string? LogoUrl { get; private set; } = logoUrl;
    public FlowState State { get; private set; } = state;
    public string Reason { get; private set; } = reason;
    public decimal PriceUsd { get; private set; } = priceUsd;
    public decimal? MarketCapUsd { get; private set; } = marketCapUsd;
    public string? ControlAddress { get; private set; } = controlAddress;
    public IReadOnlyList<AlertOutcome> Outcomes { get; private set; } = [];

    /// <summary>The next moment to grade, or null when every horizon is done.</summary>
    public DateTimeOffset? NextGradeAt { get; private set; } = at.AddMinutes(Horizons[0]);

    /// <summary>A cluster promises a rise. The other alerts are warnings, so they are right when the price falls.</summary>
    public void Grade(decimal? change, decimal? peak, decimal? controlChange)
    {
        var horizon = Horizons[Outcomes.Count];
        bool? wasRight = change is null ? null : State == FlowState.Cluster ? change > 0 : change < 0;
        Outcomes = [.. Outcomes, new(horizon, change, peak, controlChange, wasRight)];
        NextGradeAt = Outcomes.Count < Horizons.Count ? At.AddMinutes(Horizons[Outcomes.Count]) : null;
    }
}
