namespace TideWatch.Flow.Domain.Coins;

/// <param name="Trend">How far the average price moved over the last 20 candles, in percent.</param>
/// <param name="BelowHigh">How far the price is under the highest point, in percent.</param>
/// <param name="Swing">The usual distance between a candle's high and low, in percent.</param>
public sealed record ChartReading(string Pattern, string Meaning, decimal Trend, decimal BelowHigh, decimal Swing);

/// <summary>
/// Puts a name to the shape of a chart. The shapes and their limits follow GMGN's "Chart Pattern Read" skill.
/// It describes what the price did. It says nothing about what comes next.
/// </summary>
public static class ChartReader
{
    private const int Fewest = 8;

    /// <summary>The first shape that fits wins.</summary>
    private static readonly (string Name, string Meaning, Func<Shape, bool> Fits)[] Shapes =
    [
        ("Vertical run", "Straight up and still near its high. Late buyers carry the risk.", s => s.Trend > 0.25m && s.BelowHigh < 0.12m),
        ("Uptrend", "Climbing with normal dips.", s => s.Trend > 0.08m && s.BelowHigh < 0.25m),
        ("Breakdown", "More than halved from its high and still falling.", s => s.BelowHigh > 0.55m && s.Trend < -0.10m),
        ("Bounce off the lows", "Fell more than half, now lifting a little. Not the same as healthy.", s => s.BelowHigh > 0.55m && s.Trend > 0.02m),
        ("Distribution", "Well under its high and going nowhere, often because holders are selling into buyers.", s => s.BelowHigh > 0.35m && Math.Abs(s.Trend) < 0.08m),
        ("Slow bleed", "Losing ground candle after candle.", s => s.Trend < -0.20m),
        ("Basing", "Quiet and flat near its low.", s => Math.Abs(s.Trend) < 0.05m && s.Swing < 0.05m && s.AboveLow < 0.20m),
        ("Wide chop", "Big swings without direction.", s => Math.Abs(s.Trend) < 0.08m && s.Swing > 0.08m),
        ("Consolidation", "Moving sideways, no clear direction.", _ => true),
    ];

    /// <summary>Null when there are too few candles to call it a shape.</summary>
    public static ChartReading? Read(IReadOnlyList<Candle> candles)
    {
        var usable = candles.Where(c => c is { Low: > 0, High: > 0, Close: > 0 }).OrderBy(c => c.At).ToList();
        if (usable.Count < Fewest)
        {
            return null;
        }

        var shape = Shape.Of(usable);
        var (name, meaning, _) = Shapes.First(s => s.Fits(shape));
        return new(name, meaning, Percent(shape.Trend), Percent(shape.BelowHigh), Percent(shape.Swing));
    }

    private static decimal Percent(decimal share) => Math.Round(share * 100, 1);

    private sealed record Shape(decimal Trend, decimal BelowHigh, decimal AboveLow, decimal Swing)
    {
        public static Shape Of(List<Candle> candles)
        {
            var (last, high, low) = (candles[^1].Close, candles.Max(c => c.High), candles.Min(c => c.Low));
            // Averages on both ends, so one wild last candle does not decide the trend.
            var (from, to) = candles.Count >= 24
                ? (candles[^24..^19].Average(c => c.Close), candles[^5..].Average(c => c.Close))
                : (candles[0].Close, last);
            return new((to - from) / from, (high - last) / high, (last - low) / low, candles.TakeLast(14).Average(c => (c.High - c.Low) / c.Close));
        }
    }
}
