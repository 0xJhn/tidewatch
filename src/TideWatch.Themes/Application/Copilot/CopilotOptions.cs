using System.ComponentModel.DataAnnotations;

namespace TideWatch.Themes.Application.Copilot;

public sealed class CopilotOptions
{
    public const string Section = "Copilot";

    public bool Enabled { get; init; }

    [Range(0, 1000)]
    public int DailyPromptLimit { get; init; } = 20;
}
