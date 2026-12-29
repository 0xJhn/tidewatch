using TideWatch.Radar.Domain.Tokens;

namespace TideWatch.Radar.Application.Commands;

public sealed record ApplyTokenChanges(IReadOnlyCollection<ITokenChange> Changes);

public sealed class ApplyTokenChangesHandler(ITokenStore tokens, ChangeFlag changes)
{
    public async Task ExecuteAsync(ApplyTokenChanges command, CancellationToken cancellationToken)
    {
        if (await tokens.ApplyAsync(command.Changes, cancellationToken))
        {
            changes.Raise();
        }
    }
}
