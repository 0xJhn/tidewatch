using System.Net;
using System.Text.Json;
using TideWatch.Trust.Application.DeepChecks;
using TideWatch.Trust.Domain;
using TideWatch.Trust.Infrastructure.Sources;
using TideWatch.Trust.Tests.Fakes;

namespace TideWatch.Trust.Tests.Infrastructure;

public class SourceTests
{
    private readonly FakeClock _clock = new();

    [Fact]
    public async Task GeckoTerminal_reads_traders_and_skips_incomplete_pools()
    {
        var http = new FakeHttp(HttpStatusCode.OK, """
            { "data": [
              { "attributes": { "address": "a-pool", "volume_usd": { "h1": "1.5" },
                "transactions": { "h1": { "buys": 964, "sells": 523, "buyers": 384, "sellers": 295, "unique_traders": 586 } } } },
              { "attributes": { "address": "b-pool", "transactions": { "h1": { "buys": 1, "sells": 2, "unique_traders": null } } } },
              { "attributes": { "address": "c-pool", "transactions": null } },
              { "attributes": null }
            ] }
            """);

        var found = await Gecko(http).FetchAsync(
            [Sample.Candidate("a"), Sample.Candidate("b"), Sample.Candidate("c"), Sample.Candidate("missing")],
            CancellationToken.None);

        Assert.Equal(new TraderStats(1_487, 586, Sample.Noon), Assert.Single(found).Value);
        Assert.Equal("/api/v2/networks/solana/pools/multi/a-pool,b-pool,c-pool,missing-pool", http.Requests.Single().AbsolutePath);
    }

    [Fact]
    public void GeckoTerminal_asks_for_thirty_pools_at_a_time_and_skips_tokens_without_one()
    {
        var chosen = Enumerable.Range(0, 59).Select(i => Sample.Candidate($"t{i}"))
            .Append(Sample.Candidate("poolless", pool: null)).ToList();
        Assert.Equal([30, 29], Gecko(new FakeHttp(HttpStatusCode.OK, "{}")).PlanCalls(chosen).Select(c => c.Count));
    }

    [Theory]
    [InlineData("""{ "graphInsidersDetected": 454, "insiderNetworks": null, "totalHolders": 9633, "risks": [] }""", 454, 9633)]
    [InlineData("""{ "graphInsidersDetected": null }""", null, null)]
    [InlineData("{}", null, null)]
    public async Task RugCheck_reads_what_is_there(string body, int? linked, int? holders)
    {
        var http = new FakeHttp(HttpStatusCode.OK, body);
        Assert.Equal(new InsiderStats(linked, holders, Sample.Noon), await FetchAsync(http, "a"));
        Assert.Equal("/v1/tokens/a/report", http.Requests.Single().AbsolutePath);
    }

    [Theory]
    [InlineData(HttpStatusCode.NotFound)]
    [InlineData(HttpStatusCode.BadRequest)]
    public async Task RugCheck_remembers_that_a_token_is_unknown(HttpStatusCode status) =>
        Assert.Equal(new InsiderStats(null, null, Sample.Noon), await FetchAsync(new FakeHttp(status, "not json"), "a"));

    [Fact]
    public async Task Bad_answers_are_failures()
    {
        await Assert.ThrowsAsync<HttpRequestException>(() => FetchAsync(new FakeHttp(HttpStatusCode.BadGateway, ""), "a"));
        await Assert.ThrowsAsync<JsonException>(() => FetchAsync(new FakeHttp(HttpStatusCode.OK, "<html>"), "a"));
        await Assert.ThrowsAsync<HttpRequestException>(() => Gecko(new FakeHttp(HttpStatusCode.TooManyRequests, ""))
            .FetchAsync([Sample.Candidate("a")], CancellationToken.None));
    }

    [Fact]
    public async Task An_address_cannot_change_the_path()
    {
        var http = new FakeHttp(HttpStatusCode.OK, "{}");
        await FetchAsync(http, "../../x?y=1");
        Assert.Equal("/v1/tokens/..%2F..%2Fx%3Fy%3D1/report", http.Requests.Single().AbsolutePath);
    }

    [Fact]
    public void RugCheck_only_asks_about_the_first_few_without_a_recent_answer()
    {
        var options = new DeepCheckOptions { InsiderChecksPerCycle = 2 };
        var calls = new RugCheckSource(new HttpClient(), options, _clock).PlanCalls(
        [
            Sample.Candidate("fresh", insidersCheckedAt: Sample.Noon.AddMinutes(-53)),
            Sample.Candidate("stale", insidersCheckedAt: Sample.Noon.AddMinutes(-54)),
            Sample.Candidate("new"),
            Sample.Candidate("too-many"),
        ]);
        Assert.Equal(["stale", "new"], calls.Select(c => c.Single().TokenAddress));
    }

    private GeckoTerminalSource Gecko(FakeHttp http) => new(http.Client("https://gecko.test/api/v2/"), _clock);

    private async Task<IDeepEvidence> FetchAsync(FakeHttp http, string address)
    {
        var source = new RugCheckSource(http.Client("https://rug.test/"), new DeepCheckOptions(), _clock);
        var found = await source.FetchAsync([Sample.Candidate(address)], CancellationToken.None);
        return Assert.Single(found).Value;
    }
}
