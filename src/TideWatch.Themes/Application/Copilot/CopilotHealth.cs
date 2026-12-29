namespace TideWatch.Themes.Application.Copilot;

/// <summary>Remembers what went wrong with Copilot, for the status page.</summary>
public sealed class CopilotHealth
{
    private volatile string? _unavailable;
    private volatile string? _failedPrompt;

    public string? LastError => _unavailable ?? _failedPrompt;

    public void Unavailable(string reason) => _unavailable = reason;

    public void Available() => _unavailable = null;

    public void PromptFailed(string reason) => _failedPrompt = reason;

    public void PromptSucceeded() => _failedPrompt = null;
}
