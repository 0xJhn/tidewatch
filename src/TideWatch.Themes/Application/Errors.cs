namespace TideWatch.Themes.Application;

/// <summary>The theme, token or suggestion asked for does not exist.</summary>
public sealed class NotFoundException(string message) : Exception(message);

/// <summary>The request makes sense but clashes with a rule or with what is stored.</summary>
public sealed class ConflictException(string message) : Exception(message);
