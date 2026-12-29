using System.Net;
using System.Text;
using Microsoft.Extensions.Logging.Abstractions;
using TideWatch.Discovery.Infrastructure.GeckoTerminal;
using TideWatch.Discovery.Tests.Fakes;

namespace TideWatch.Discovery.Tests;

public class BusiestTokensTests
{
    private readonly FakePages _api = new();

    [Fact]
    public async Task Near_empty_pools_odd_addresses_and_repeats_are_skipped()
    {
        _api.Pages.Add($$"""
            { "data": [{{Pool(1)}}, {{Pool(1)}}, {{Pool(2, "\"9999\"")}}, {{Pool(3, "null")}}, {},
              { "attributes": { "reserve_in_usd": "50000" }, "relationships": { "base_token": { "data": { "id": "solana_a/b" } } } },
              { "attributes": { "reserve_in_usd": "50000" }, "relationships": { "base_token": { "data": { "id": "eth_{{Sample.Address(4)}}" } } } },
              {{Pool(5)}}] }
            """);

        Assert.Equal([Sample.Address(1), Sample.Address(5)], await Find());
    }

    [Fact]
    public async Task Reads_on_until_a_page_is_not_full()
    {
        _api.Pages.AddRange([Page(0, 20), Page(20, 20), Page(40, 3), Page(60, 20)]);

        Assert.Equal(43, (await Find()).Count);
        Assert.Equal(
            Enumerable.Range(1, 3).Select(n => $"/api/v2/networks/solana/trending_pools?duration=1h&page={n}"),
            _api.Requests);
    }

    [Fact]
    public async Task Stops_after_the_last_free_page()
    {
        _api.Pages.AddRange(Enumerable.Range(0, 12).Select(n => Page(n * 20, 20)));

        Assert.Equal(200, (await Find()).Count);
    }

    [Fact]
    public async Task A_failing_page_keeps_what_was_already_found()
    {
        _api.Pages.AddRange([Page(0, 20), "not json", Page(40, 20)]);

        Assert.Equal(20, (await Find()).Count);
    }

    [Fact]
    public async Task When_the_first_page_fails_the_source_fails() =>
        await Assert.ThrowsAsync<HttpRequestException>(Find);

    private async Task<IReadOnlyList<string>> Find()
    {
        var http = new HttpClient(_api) { BaseAddress = new Uri("https://gecko.test/api/v2/") };
        var found = await new BusiestTokensSource(http, NullLogger<BusiestTokensSource>.Instance).FindAsync(default);
        return [.. found.Select(c => c.Address)];
    }

    private static string Page(int from, int count) =>
        $$"""{ "data": [{{string.Join(',', Enumerable.Range(from, count).Select(n => Pool(n)))}}] }""";

    private static string Pool(int number, string liquidity = "\"25000.5\"") =>
        $$"""
        { "attributes": { "reserve_in_usd": {{liquidity}} },
          "relationships": { "base_token": { "data": { "id": "solana_{{Sample.Address(number)}}" } } } }
        """;

    /// <summary>Answers each call with the next page, and with 429 when there is none.</summary>
    private sealed class FakePages : HttpMessageHandler
    {
        public List<string> Pages { get; } = [];
        public List<string> Requests { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests.Add(request.RequestUri!.PathAndQuery);
            return Task.FromResult(Requests.Count > Pages.Count
                ? new HttpResponseMessage(HttpStatusCode.TooManyRequests)
                : new HttpResponseMessage
                {
                    Content = new StringContent(Pages[Requests.Count - 1], Encoding.UTF8, "application/json"),
                });
        }
    }
}
