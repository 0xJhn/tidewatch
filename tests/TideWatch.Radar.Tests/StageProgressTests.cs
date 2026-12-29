using TideWatch.Radar.Domain.Stages;

namespace TideWatch.Radar.Tests;

public class StageProgressTests
{
    private static readonly DateTimeOffset WarmedUp = FakeClock.Start + StageProgress.WarmUp;

    [Fact]
    public void A_change_is_a_signal_only_when_it_holds_for_two_snapshots()
    {
        var first = Steady().Next(Stage.Heating, WarmedUp);
        var second = first.Next(Stage.Heating, WarmedUp.AddMinutes(1));
        var third = second.Next(Stage.Heating, WarmedUp.AddMinutes(2));

        Assert.Equal((null, Stage.Steady), (first.ChangedFrom, first.Settled));
        Assert.Equal((Stage.Steady, Stage.Heating), (second.ChangedFrom, second.Settled));
        Assert.Null(third.ChangedFrom);
    }

    [Fact]
    public void Flapping_around_a_threshold_never_signals()
    {
        var progress = Steady();
        for (var minute = 0; minute < 20; minute++)
        {
            progress = progress.Next(minute % 2 == 0 ? Stage.Early : Stage.Steady, WarmedUp.AddMinutes(minute));
            Assert.Null(progress.ChangedFrom);
        }

        Assert.Equal(Stage.Steady, progress.Settled);
    }

    [Fact]
    public void The_first_snapshots_only_set_the_starting_stage()
    {
        var progress = StageProgress.Start(Stage.Quiet, FakeClock.Start);
        for (var minute = 1; minute < 10; minute++)
        {
            progress = progress.Next(Stage.Heating, FakeClock.Start.AddMinutes(minute));
            Assert.Null(progress.ChangedFrom);
        }

        Assert.Equal(Stage.Heating, progress.Settled);
        Assert.Null(progress.Next(Stage.Heating, WarmedUp).ChangedFrom);
    }

    private static StageProgress Steady() => StageProgress.Start(Stage.Steady, FakeClock.Start);
}
