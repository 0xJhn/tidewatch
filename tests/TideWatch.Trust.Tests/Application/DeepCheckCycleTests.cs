using Microsoft.Extensions.Logging.Abstractions;
using TideWatch.Trust.Application.DeepChecks;
using TideWatch.Trust.Domain;
using TideWatch.Trust.Tests.Fakes;

namespace TideWatch.Trust.Tests.Application;

public class DeepCheckCycleTests
{
    private readonly DeepCheckStatus _status = new();
    private readonly FakeSink _sink = new();
    private readonly FakeClock _clock = new();

    [Fact]
    public async Task One_failing_source_does_not_stop_the_other()
    {
        await RunAsync(new FakeSource("Broken", _ => throw new HttpRequestException("no answer")), new FakeSource("Fine"));

        Assert.Equal(["a", "b", "c", "d"], _sink.Recorded);
        Assert.Equal(Sample.Noon, _status.LastDeepCheckAt);
        Assert.Equal("Broken: no answer", _status.LastError);
    }

    [Fact]
    public async Task One_failing_call_does_not_stop_the_rest_of_the_round()
    {
        await RunAsync(new FakeSource("Flaky", address => address == "b" ? throw new TimeoutException("too slow") : true));

        Assert.Equal(["a", "c", "d"], _sink.Recorded);
        Assert.Equal("Flaky: too slow", _status.LastError);
    }

    [Fact]
    public async Task A_source_that_keeps_failing_is_left_alone_until_the_next_round()
    {
        var broken = new FakeSource("Broken", _ => throw new HttpRequestException("down"));
        await RunAsync(broken);
        Assert.Equal(3, broken.Calls);
        Assert.Null(_status.LastDeepCheckAt);
    }

    [Fact]
    public async Task A_good_round_clears_the_error()
    {
        await RunAsync(new FakeSource("Source", _ => throw new HttpRequestException("down")));
        await RunAsync(new FakeSource("Source"));
        Assert.Null(_status.LastError);
    }

    [Fact]
    public async Task Only_recently_seen_tokens_are_considered()
    {
        var candidates = new FakeCandidates();
        await Cycle(candidates, []).RunAsync(CancellationToken.None);
        Assert.Equal(Sample.Noon.AddMinutes(-15), candidates.Since);
    }

    [Fact]
    public async Task Stopping_the_service_is_not_a_source_error()
    {
        using var stopping = new CancellationTokenSource();
        var source = new FakeSource("Source", _ =>
        {
            stopping.Cancel();
            throw new OperationCanceledException(stopping.Token);
        });
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Cycle(new FakeCandidates(), [source]).RunAsync(stopping.Token));
        Assert.Null(_status.LastError);
    }

    private Task<int> RunAsync(params IEvidenceSource[] sources) =>
        Cycle(new FakeCandidates(), sources).RunAsync(CancellationToken.None);

    private DeepCheckCycle Cycle(IDeepCheckCandidates candidates, IEvidenceSource[] sources)
    {
        var options = new DeepCheckOptions();
        var runner = new SourceRunner(_sink, _status, _clock, NullLogger<SourceRunner>.Instance);
        return new DeepCheckCycle(candidates, new DeepCheckSelection(options), sources, runner, options, _clock);
    }

    private sealed class FakeCandidates : IDeepCheckCandidates
    {
        public DateTimeOffset Since { get; private set; }

        public Task<IReadOnlyList<DeepCheckCandidate>> SeenSinceAsync(DateTimeOffset since, CancellationToken cancellationToken)
        {
            Since = since;
            return Task.FromResult<IReadOnlyList<DeepCheckCandidate>>(
                [Sample.Candidate("a", 4), Sample.Candidate("b", 3), Sample.Candidate("c", 2), Sample.Candidate("d", 1)]);
        }
    }

    private sealed class FakeSource(string name, Func<string, bool>? answer = null) : IEvidenceSource
    {
        public string Name => name;
        public int Calls { get; private set; }

        public IReadOnlyList<IReadOnlyList<DeepCheckCandidate>> PlanCalls(IReadOnlyList<DeepCheckCandidate> chosen) =>
            [.. chosen.Chunk(1)];

        public async Task<IReadOnlyDictionary<string, IDeepEvidence>> FetchAsync(
            IReadOnlyList<DeepCheckCandidate> call, CancellationToken cancellationToken)
        {
            Calls++;
            await Task.Yield();
            var address = call.Single().TokenAddress;
            answer?.Invoke(address);
            return new Dictionary<string, IDeepEvidence> { [address] = new TraderStats(1, 1, Sample.Noon) };
        }
    }

    private sealed class FakeSink : IEvidenceSink
    {
        public List<string> Recorded { get; } = [];

        public Task RecordAsync(IReadOnlyDictionary<string, IDeepEvidence> findings, CancellationToken cancellationToken)
        {
            Recorded.AddRange(findings.Keys);
            return Task.CompletedTask;
        }
    }
}
