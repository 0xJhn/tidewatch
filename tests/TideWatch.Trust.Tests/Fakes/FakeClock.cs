namespace TideWatch.Trust.Tests.Fakes;

internal sealed class FakeClock : TimeProvider
{
    public DateTimeOffset Now { get; set; } = Sample.Noon;

    public override DateTimeOffset GetUtcNow() => Now;
}
