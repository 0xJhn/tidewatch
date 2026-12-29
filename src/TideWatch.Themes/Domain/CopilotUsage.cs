namespace TideWatch.Themes.Domain;

/// <summary>How many prompts we sent on one UTC day.</summary>
public sealed class CopilotUsage(DateOnly day)
{
    public DateOnly Day { get; private set; } = day;
    public int Prompts { get; private set; }

    public void CountPrompt() => Prompts++;
}
