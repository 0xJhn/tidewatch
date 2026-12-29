using GitHub.Copilot;
using GitHub.Copilot.Rpc;
using TideWatch.Themes.Application.Copilot;

namespace TideWatch.Themes.Infrastructure.Copilot;

/// <summary>Talks to GitHub Copilot through the official SDK, which runs Copilot as a child process.</summary>
public sealed class CopilotSdkChat(ILogger<CopilotSdkChat> logger) : ICopilotChat, IAsyncDisposable
{
    private static readonly TimeSpan AnswerTimeout = TimeSpan.FromMinutes(2);

    // A folder of its own: Copilot sees no project files, and our sessions stay out of the owner's history.
    private static readonly string Home = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "TideWatch", "copilot");

    private CopilotClient? _client;

    public async Task EnsureReadyAsync(CancellationToken cancellationToken)
    {
        _client ??= await StartAsync(cancellationToken);

        bool signedIn;
        try
        {
            signedIn = (await _client.GetAuthStatusAsync(cancellationToken)).IsAuthenticated;
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            await DisposeAsync();
            throw new CopilotUnavailableException("Copilot stopped responding. It will be started again shortly.", e);
        }

        if (!signedIn)
        {
            throw new CopilotUnavailableException(
                "Copilot is not signed in. Sign in with the GitHub CLI (gh auth login), using an account that has Copilot.");
        }
    }

    public async Task<string> AskAsync(string instructions, string data, CancellationToken cancellationToken)
    {
        var client = _client ?? throw new InvalidOperationException($"Call {nameof(EnsureReadyAsync)} first.");
        await using var session = await client.CreateSessionAsync(
            new SessionConfig
            {
                AvailableTools = [],
                OnPermissionRequest = (_, _) => Task.FromResult<PermissionDecision>(
                    PermissionDecision.Reject("TideWatch allows no actions.")),
                SystemMessage = new SystemMessageConfig { Mode = SystemMessageMode.Replace, Content = instructions },
                WorkingDirectory = Home,
            },
            cancellationToken);

        try
        {
            var answer = await session.SendAndWaitAsync(
                new MessageOptions { Prompt = data }, AnswerTimeout, cancellationToken);
            return answer?.Data.Content ?? throw new InvalidOperationException("Copilot gave no answer.");
        }
        finally
        {
            await client.DeleteSessionAsync(session.SessionId, CancellationToken.None);
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_client is { } client)
        {
            _client = null;
            await client.DisposeAsync();
        }
    }

    private async Task<CopilotClient> StartAsync(CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(Home);
        var client = new CopilotClient(new CopilotClientOptions
        {
            Mode = CopilotClientMode.Empty,
            BaseDirectory = Home,
            WorkingDirectory = Home,
            Logger = logger,
        });
        try
        {
            await client.StartAsync(cancellationToken);
            return client;
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            await client.DisposeAsync();
            throw new CopilotUnavailableException(
                "Copilot could not start. If this build left out its runtime, build with -p:CopilotSkipCliDownload=false (a 100 MB download).",
                e);
        }
    }
}
