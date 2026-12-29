using TideWatch.Radar.Domain.Stages;
using TideWatch.Radar.Domain.Themes;

namespace TideWatch.Radar.Domain.Signals;

public sealed record TokenPrice(string Address, double PriceUsd);

/// <summary>A theme settled into another stage. Promising ones are graded later against real prices.</summary>
public sealed class Signal
{
    public static readonly IReadOnlyList<int> HorizonsHours = [1, 24];

    public required Guid Id { get; init; }
    public required DateTimeOffset At { get; init; }
    public required string ThemeSlug { get; init; }
    public required string ThemeName { get; init; }
    public string? Icon { get; init; }
    public required Stage From { get; init; }
    public required Stage To { get; init; }
    public required string Reason { get; init; }

    /// <summary>The theme's prices at the signal.</summary>
    public required IReadOnlyList<TokenPrice> Prices { get; init; }

    /// <summary>Prices of the theme with the most raw volume at that moment: what "just sort by volume" would pick.</summary>
    public required IReadOnlyList<TokenPrice> LeaderPrices { get; init; }

    public required List<SignalOutcome> Outcomes { get; init; }

    public static Signal Raise(
        ThemeSnapshot theme, Stage from, IReadOnlyList<TokenPrice> prices, IReadOnlyList<TokenPrice> leaderPrices)
    {
        var isPrediction = theme.SettledStage is Stage.Heating or Stage.Early;
        return new Signal
        {
            Id = Guid.CreateVersion7(theme.At),
            At = theme.At,
            ThemeSlug = theme.Slug,
            ThemeName = theme.Name,
            Icon = theme.Icon,
            From = from,
            To = theme.SettledStage,
            Reason = theme.Reason,
            Prices = isPrediction ? prices : [],
            LeaderPrices = isPrediction ? leaderPrices : [],
            Outcomes = isPrediction
                ? [.. HorizonsHours.Select(hours => new SignalOutcome(hours, theme.At.AddHours(hours)))]
                : [],
        };
    }

    /// <summary>Closes every outcome that is due.</summary>
    /// <param name="freshPrices">Current price per token address, fresh ones only.</param>
    public void Grade(DateTimeOffset at, IReadOnlyDictionary<string, double> freshPrices)
    {
        foreach (var outcome in Outcomes.Where(o => o.ClosedAt is null && o.DueAt <= at))
        {
            outcome.Close(at, PriceMove.Median(Prices, freshPrices), PriceMove.Median(LeaderPrices, freshPrices));
        }
    }
}
