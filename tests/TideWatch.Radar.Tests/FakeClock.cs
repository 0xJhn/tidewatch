namespace TideWatch.Radar.Tests;

public sealed class FakeClock : TimeProvider
{
    public static readonly DateTimeOffset Start = new(2026, 12, 29, 12, 0, 0, TimeSpan.Zero);

    public DateTimeOffset Now { get; set; } = Start;

    public override DateTimeOffset GetUtcNow() => Now;
}
