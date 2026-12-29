namespace TideWatch.Trust.Domain;

public sealed record Flag(string Code, string Label, string Detail, int Weight);

/// <summary>One clue that volume may be faked. Returns null when the clue is absent or the data is missing.</summary>
public interface IVolumeFlag
{
    Flag? Check(Evidence evidence);
}
