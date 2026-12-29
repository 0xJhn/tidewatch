namespace TideWatch.Radar.Domain.Stages;

/// <summary>The order themes are listed in. A theme that moves as a whole comes before one carried by a single coin.</summary>
public static class StageRanking
{
    private static readonly Stage[] Order =
        [Stage.Heating, Stage.Early, Stage.OneCoin, Stage.Steady, Stage.Fading, Stage.Quiet];

    public static int Rank(this Stage stage) => Array.IndexOf(Order, stage);
}
