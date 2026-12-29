using Microsoft.EntityFrameworkCore;

namespace TideWatch.Themes.Infrastructure;

/// <summary>
/// Runs a use case again, from fresh data, when a token changed while it was working.
/// Every attempt gets its own scope, so nothing of a failed attempt is saved or sent.
/// </summary>
public sealed class ConflictRetry(IServiceScopeFactory scopes)
{
    private const int MaxAttempts = 5;

    public async Task<TResult> RunAsync<TUseCase, TResult>(Func<TUseCase, Task<TResult>> work) where TUseCase : notnull
    {
        for (var attempt = 1; ; attempt++)
        {
            await using var scope = scopes.CreateAsyncScope();
            try
            {
                return await work(scope.ServiceProvider.GetRequiredService<TUseCase>());
            }
            catch (DbUpdateConcurrencyException) when (attempt < MaxAttempts)
            {
            }
        }
    }

    public Task RunAsync<TUseCase>(Func<TUseCase, Task> work) where TUseCase : notnull =>
        RunAsync<TUseCase, bool>(async useCase =>
        {
            await work(useCase);
            return true;
        });
}
