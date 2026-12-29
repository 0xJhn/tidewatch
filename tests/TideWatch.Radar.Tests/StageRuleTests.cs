using TideWatch.Radar.Domain.Stages;
using TideWatch.Radar.Domain.Themes;

namespace TideWatch.Radar.Tests;

public class StageRuleTests
{
    private static readonly StageThresholds Thresholds = new();

    private readonly StageClassifier _classifier = new(
    [
        new QuietRule(Thresholds), new OneCoinRule(Thresholds), new HeatingRule(Thresholds),
        new EarlyRule(Thresholds), new FadingRule(Thresholds), new SteadyRule(),
    ]);

    [Fact]
    public void Every_stage_has_a_rank_and_one_coin_never_beats_a_broad_move()
    {
        Assert.Equal(Enumerable.Range(0, 6), Enum.GetValues<Stage>().Select(s => s.Rank()).Order());
        Assert.True(Stage.Early.Rank() < Stage.OneCoin.Rank());
    }

    [Theory]
    // Quiet: under three active tokens, whatever the growth, or no baseline.
    [InlineData(2, 10, 5, 9.0, 0.1, Stage.Quiet)]
    [InlineData(3, 10, 5, 9.0, 0.1, Stage.Heating)]
    [InlineData(10, 10, 5, null, 0.1, Stage.Quiet)]
    // OneCoin: from 1.2x like Early, strictly over 60%, and fewer than three rising.
    [InlineData(10, 10, 2, 1.2, 0.61, Stage.OneCoin)]
    [InlineData(10, 10, 2, 1.19, 0.61, Stage.Steady)]
    [InlineData(10, 10, 2, 1.2, 0.6, Stage.Early)]
    [InlineData(10, 10, 3, 1.2, 0.61, Stage.Early)]
    [InlineData(5, 5, 2, 5.0, 0.9, Stage.OneCoin)]
    // Heating: from 2x, at least three and at least 40% rising.
    [InlineData(15, 15, 6, 2.0, 0.2, Stage.Heating)]
    [InlineData(15, 15, 6, 1.99, 0.2, Stage.Early)]
    [InlineData(15, 15, 5, 2.0, 0.2, Stage.Early)]
    [InlineData(4, 4, 2, 2.0, 0.2, Stage.Early)]
    [InlineData(10, 10, 5, 3.0, 0.9, Stage.Heating)]
    // Early from 1.2x, Fading strictly below 0.8x, Steady in between.
    [InlineData(10, 10, 0, 1.2, 0.2, Stage.Early)]
    [InlineData(10, 10, 9, 1.19, 0.2, Stage.Steady)]
    [InlineData(10, 10, 9, 0.8, 0.2, Stage.Steady)]
    [InlineData(10, 10, 9, 0.79, 0.2, Stage.Fading)]
    public void Each_stage_starts_exactly_at_its_threshold(
        int active, int count, int rising, double? growth, double topShare, Stage expected) =>
        Assert.Equal(expected, _classifier.Classify(Numbers(active, count, rising, growth, topShare)).Stage);

    [Theory]
    [InlineData(1, 5, 0, 1.0, "Only 1 coin traded in the last hour")]
    [InlineData(20, 20, 14, 3.04, "14 of 20 coins rising, 3.0x normal volume")]
    [InlineData(5, 5, 1, 2.0, "One coin makes 72% of the volume, 1 of 5 coins rising, 2.0x normal volume")]
    public void Reasons_are_plain_and_have_numbers(int active, int count, int rising, double growth, string expected) =>
        Assert.Equal(expected, _classifier.Classify(Numbers(active, count, rising, growth, 0.72)).Reason);

    private static ThemeNumbers Numbers(int active, int count, int rising, double? growth, double topShare) =>
        new(count, active, 0, rising, 1000, 1000, 500, growth, topShare, 0);
}
