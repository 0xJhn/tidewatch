using TideWatch.Radar.Domain.Themes;

namespace TideWatch.Radar.Domain.Stages;

/// <summary>Recognises one stage. Rules are tried in order and the first match wins.</summary>
public interface IStageRule
{
    /// <summary>Null when the theme is not in this stage.</summary>
    StageVerdict? Judge(ThemeNumbers numbers);
}

/// <param name="Reason">A short explanation with numbers. Never contains text from tokens.</param>
public sealed record StageVerdict(Stage Stage, string Reason);
