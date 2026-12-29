using TideWatch.Radar.Domain.Themes;

namespace TideWatch.Radar.Tests;

public class ThemeCalculatorTests
{
    private readonly ThemeCalculator _calculator = new([new RecordedHistoryBaseline(), new TokenDayBaseline()]);

    [Fact]
    public void Numbers_match_a_hand_worked_example()
    {
        var numbers = _calculator.Calculate(Make.ThemeMarket(
            // Normal hour (2500 - 200) / 23 = 100.
            Make.Token(200, 2500, ageHours: 100, changeH1: 10),
            // Normal hour (900 - 300) / (7 - 1) = 100, half trusted: 50. Current 150.
            Make.Token(300, 900, ageHours: 7, changeH1: -4, share: 0.5),
            // Fake volume: counts as raw only, and its price does not count as rising.
            Make.Token(5000, 9000, changeH1: 80, share: 0)));

        Assert.Equal(5500, numbers.RawVolumeH1, 6);
        Assert.Equal(350, numbers.TrustedVolumeH1, 6);
        Assert.Equal(150, numbers.NormalVolumeH1, 6);
        Assert.Equal(350.0 / 150, numbers.Growth!.Value, 6);
        Assert.Equal(200.0 / 350, numbers.TopTokenShare, 6);
        Assert.Equal(3, numbers.MedianPriceChangeH1, 6);
        Assert.Equal((3, 3, 1, 1), (numbers.TokenCount, numbers.ActiveTokens, numbers.NewTokensH24, numbers.TokensRising));
    }

    [Fact]
    public void Tokens_without_a_usable_age_count_as_volume_but_not_as_growth()
    {
        var numbers = _calculator.Calculate(Make.ThemeMarket(
            Make.Token(100, 2400),
            Make.Token(50_000, 60_000, ageHours: 1.9),
            Make.Token(70_000, 80_000, ageHours: null)));

        Assert.Equal(120_100, numbers.TrustedVolumeH1, 6);
        Assert.Equal(1, numbers.Growth!.Value, 6);
        Assert.Equal(1, numbers.NewTokensH24);
    }

    [Fact]
    public void A_token_of_exactly_two_hours_old_has_a_baseline_of_one_hour()
    {
        var numbers = _calculator.Calculate(Make.ThemeMarket(Make.Token(300, 400, ageHours: 2)));

        Assert.Equal(100, numbers.NormalVolumeH1, 6);
        Assert.Equal(3, numbers.Growth!.Value, 6);
    }

    [Fact]
    public void Growth_is_null_without_a_baseline()
    {
        Assert.Null(_calculator.Calculate(Make.ThemeMarket()).Growth);
        Assert.Null(_calculator.Calculate(Make.ThemeMarket(Make.Token(100, 200, ageHours: 1))).Growth);
        Assert.Null(_calculator.Calculate(Make.ThemeMarket(Make.Token(100, 2400, share: 0))).Growth);
    }

    [Fact]
    public void Tokens_without_volume_or_price_change_are_not_rising()
    {
        var numbers = _calculator.Calculate(Make.ThemeMarket(
            Make.Token(0, 2300, changeH1: 5), Make.Token(100, 2400, changeH1: null), Make.Token(100, 2400, changeH1: 0)));

        Assert.Equal(0, numbers.TokensRising);
        Assert.Equal(2, numbers.ActiveTokens);
    }

    [Fact]
    public void Twelve_recorded_hours_replace_the_token_baseline()
    {
        // Hours 1 to 12 average 200. The point from half an hour ago overlaps with now and is ignored.
        VolumePoint[] history =
        [
            new(FakeClock.Start.AddMinutes(-30), 9999),
            .. Enumerable.Range(1, 12).Select(h => new VolumePoint(FakeClock.Start.AddHours(-h), h % 2 == 0 ? 100 : 300)),
        ];
        var market = Make.ThemeMarket(Make.Token(500, 2800), Make.Token(100, 100, ageHours: 1));

        var numbers = _calculator.Calculate(market with { History = history });

        Assert.Equal(200, numbers.NormalVolumeH1, 6);
        Assert.Equal(3, numbers.Growth!.Value, 6);
    }

    [Fact]
    public void Eleven_recorded_hours_are_not_enough()
    {
        // Many points, but they cover eleven different hours.
        var history = Enumerable.Range(4, 44).Select(q => new VolumePoint(FakeClock.Start.AddMinutes(-15 * q), 1)).ToList();

        Assert.Null(new RecordedHistoryBaseline().Measure(Make.ThemeMarket(Make.Token(1, 2)) with { History = history }));
    }
}
