using TideWatch.Radar.Domain.Signals;

namespace TideWatch.Radar.Tests;

public class PriceMoveTests
{
    private static readonly TokenPrice[] Before = [new("a", 1), new("b", 2), new("c", 4), new("d", 10)];

    [Fact]
    public void Takes_the_median_change_in_percent() =>
        // +10%, -50%, +100%, +20%.
        Assert.Equal(15, Median(("a", 1.1), ("b", 1), ("c", 8), ("d", 12))!.Value, 6);

    [Fact]
    public void Half_the_prices_are_enough_but_fewer_are_not()
    {
        Assert.Equal(15, Median(("a", 1.1), ("d", 12))!.Value, 6);
        Assert.Null(Median(("a", 1.1)));
        Assert.Null(PriceMove.Median([], new Dictionary<string, double>()));
    }

    private static double? Median(params (string Address, double Price)[] after) =>
        PriceMove.Median(Before, after.ToDictionary(p => p.Address, p => p.Price));
}
