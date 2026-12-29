namespace TideWatch.Themes.Application.Copilot;

/// <summary>A one-question conversation with Copilot, without tools.</summary>
public interface ICopilotChat
{
    /// <exception cref="CopilotUnavailableException">Copilot can't be used, for example because nobody signed in.</exception>
    Task EnsureReadyAsync(CancellationToken cancellationToken);

    Task<string> AskAsync(string instructions, string data, CancellationToken cancellationToken);
}

/// <summary>The message is shown to the owner as is.</summary>
public sealed class CopilotUnavailableException(string message, Exception? inner = null) : Exception(message, inner);
