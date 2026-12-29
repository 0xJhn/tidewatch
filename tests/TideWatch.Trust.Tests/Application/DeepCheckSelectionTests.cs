using TideWatch.Trust.Application.DeepChecks;
using TideWatch.Trust.Tests.Fakes;

namespace TideWatch.Trust.Tests.Application;

public class DeepCheckSelectionTests
{
    [Fact]
    public void Suspicious_tokens_come_first_then_the_busiest() =>
        Assert.Equal(["worst", "odd-busy", "odd", "busy"], Pick(new() { TokensPerCycle = 4 },
            Sample.Candidate("quiet", volume: 1),
            Sample.Candidate("busy", volume: 900),
            Sample.Candidate("odd", volume: 5, weight: 1),
            Sample.Candidate("odd-busy", volume: 50, weight: 1),
            Sample.Candidate("worst", volume: 2, weight: 3)));

    [Fact]
    public void Suspicious_tokens_leave_room_for_the_busiest() =>
        Assert.Equal(["odd1", "busy1", "busy2"], Pick(new() { TokensPerCycle = 3, SuspiciousPerCycle = 1 },
            Sample.Candidate("odd1", volume: 3, weight: 1),
            Sample.Candidate("odd2", volume: 2, weight: 1),
            Sample.Candidate("busy1", volume: 9),
            Sample.Candidate("busy2", volume: 8)));

    [Fact]
    public void Sixty_tokens_at_most_and_none_twice()
    {
        var picked = Pick(new(), [.. Enumerable.Range(0, 100).Select(i => Sample.Candidate($"t{i}", volume: i, weight: i % 2))]);
        Assert.Equal(60, picked.Distinct().Count());
        Assert.Equal(60, picked.Count);
    }

    [Fact]
    public void Nothing_to_pick_from() => Assert.Empty(Pick(new()));

    private static List<string> Pick(DeepCheckOptions options, params DeepCheckCandidate[] candidates) =>
        [.. new DeepCheckSelection(options).Pick(candidates).Select(c => c.TokenAddress)];
}
