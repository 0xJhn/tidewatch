namespace TideWatch.Radar.Application;

/// <summary>Remembers that a token changed since the last snapshot.</summary>
public sealed class ChangeFlag
{
    private int _raised;

    public void Raise() => Interlocked.Exchange(ref _raised, 1);

    public bool TryLower() => Interlocked.Exchange(ref _raised, 0) == 1;
}
