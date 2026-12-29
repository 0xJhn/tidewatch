namespace TideWatch.Flow.Application;

public sealed record Page<T>(IReadOnlyList<T> Items, int Total);
