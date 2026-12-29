using TideWatch.Flow.Contracts;
using Wolverine.ErrorHandling;
using Wolverine.Runtime.Handlers;

namespace TideWatch.Flow.Application;

public static class ThemeAssignedHandler
{
    /// <summary>Two messages about the same new coin can collide. Trying again finds the first one saved.</summary>
    public static void Configure(HandlerChain chain) =>
        chain.OnAnyException().RetryWithCooldown(
            TimeSpan.FromMilliseconds(50), TimeSpan.FromMilliseconds(250), TimeSpan.FromSeconds(1));

    public static Task Handle(ThemeAssigned message, IThemeStore themes, CancellationToken cancellationToken) =>
        themes.AssignAsync(
            message.TokenAddress, message.ThemeSlug, message.ThemeName, message.ThemeIcon,
            message.AssignedAt.ToUniversalTime(), cancellationToken);
}
