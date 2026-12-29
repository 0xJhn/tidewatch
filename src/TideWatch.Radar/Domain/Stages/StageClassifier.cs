using TideWatch.Radar.Domain.Themes;

namespace TideWatch.Radar.Domain.Stages;

public sealed class StageClassifier(IEnumerable<IStageRule> orderedRules)
{
    public StageVerdict Classify(ThemeNumbers numbers) =>
        orderedRules.Select(rule => rule.Judge(numbers)).First(verdict => verdict is not null)!;
}
