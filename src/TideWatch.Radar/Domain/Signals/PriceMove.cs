namespace TideWatch.Radar.Domain.Signals;

public static class PriceMove
{
    /// <summary>Median change in percent, or null when fewer than half the tokens still have a price.</summary>
    public static double? Median(IReadOnlyList<TokenPrice> before, IReadOnlyDictionary<string, double> after)
    {
        var changes = before
            .Where(p => after.ContainsKey(p.Address))
            .Select(p => (after[p.Address] / p.PriceUsd - 1) * 100)
            .ToList();
        return changes.Count * 2 >= before.Count ? changes.Median() : null;
    }
}
