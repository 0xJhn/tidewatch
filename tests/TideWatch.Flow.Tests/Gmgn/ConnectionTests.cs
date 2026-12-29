using System.Net;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Logging.Abstractions;
using TideWatch.Flow.Infrastructure.Gmgn;
using TideWatch.Flow.Tests.Fakes;

namespace TideWatch.Flow.Tests.Gmgn;

public class ConnectionTests
{
    private const string Key = "gmgn_test_key";
    private static readonly GmgnRequest Request = GmgnRequest.Get("/v1/test", 1, ("chain", "sol"));

    private readonly FakeClock _clock = new();
    private readonly FakeGmgn _gmgn = new();
    private readonly GmgnPause _pause;
    private readonly GmgnHealth _health = new();

    public ConnectionTests() => _pause = new GmgnPause(_clock);

    private sealed record Answer(string? Name);

    [Fact]
    public async Task The_key_travels_in_the_header_and_never_in_the_address()
    {
        await Connect().SendAsync<Answer>(Request, default);

        var (_, uri, key, _) = Assert.Single(_gmgn.Requests);
        Assert.Equal(Key, key);
        Assert.DoesNotContain(Key, uri.AbsoluteUri);
        var query = QueryHelpers.ParseQuery(uri.Query);
        Assert.Equal("sol", query["chain"]);
        Assert.Equal(_clock.Now.ToUnixTimeSeconds().ToString(), query["timestamp"]);
        Assert.True(Guid.TryParse(query["client_id"], out _));
    }

    [Fact]
    public async Task Every_request_has_its_own_id_because_GMGN_refuses_repeats()
    {
        var connection = Connect();
        await connection.SendAsync<Answer>(Request, default);
        await connection.SendAsync<Answer>(Request, default);
        Assert.Equal(2, _gmgn.Requests.Select(r => QueryHelpers.ParseQuery(r.Uri.Query)["client_id"].ToString()).Distinct().Count());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public async Task Without_a_key_nothing_is_sent(string? key)
    {
        var failure = await Fails(Connect(key));
        Assert.Equal(GmgnProblem.NoKey, failure.Problem);
        Assert.Empty(_gmgn.Requests);
    }

    [Fact]
    public async Task A_rate_limit_silences_every_caller_until_the_moment_GMGN_names()
    {
        var reset = _clock.Now.AddSeconds(30);
        (_gmgn.Status, _gmgn.ErrorBody) = (HttpStatusCode.TooManyRequests, """{"code":429,"error":"RATE_LIMIT_EXCEEDED"}""");
        _gmgn.Headers["X-RateLimit-Reset"] = reset.ToUnixTimeSeconds().ToString();
        var connection = Connect();

        Assert.Equal(GmgnProblem.Paused, (await Fails(connection)).Problem);
        Assert.Equal(GmgnProblem.Paused, (await Fails(connection)).Problem);
        Assert.Single(_gmgn.Requests);

        _clock.Now = reset.AddSeconds(2);
        _gmgn.Status = HttpStatusCode.OK;
        await connection.SendAsync<Answer>(Request, default);
        Assert.Equal(2, _gmgn.Requests.Count);
        Assert.Null(_health.Report.Problem);
    }

    [Fact]
    public async Task A_route_that_turns_out_dearer_waits_longer_the_next_time()
    {
        var reset = _clock.Now.AddSeconds(1);
        (_gmgn.Status, _gmgn.ErrorBody) = (HttpStatusCode.TooManyRequests, """{"error":"RATE_LIMIT_EXCEEDED","weight":4}""");
        _gmgn.Headers["X-RateLimit-Reset"] = reset.ToUnixTimeSeconds().ToString();
        _gmgn.Headers["X-RateLimit-Remaining"] = "0";
        var connection = Connect();
        await Fails(connection);

        _gmgn.Status = HttpStatusCode.OK;
        _gmgn.Headers.Remove("X-RateLimit-Reset");
        _clock.Now = reset.AddSeconds(2); // Long enough to be full again.
        await connection.SendAsync<Answer>(Request, default);
        var before = _clock.Now;
        await connection.SendAsync<Answer>(Request, default);

        Assert.Equal(1, (_clock.Now - before).TotalSeconds, 0.01); // Four units at four a second, not one.
    }

    [Fact]
    public async Task A_refused_key_is_reported_without_showing_it()
    {
        (_gmgn.Status, _gmgn.ErrorBody) = (HttpStatusCode.Unauthorized, $$"""{"code":401,"error":"AUTH_KEY_INVALID","message":"bad key {{Key}}"}""");
        var failure = await Fails(Connect());
        Assert.Equal(GmgnProblem.KeyRefused, failure.Problem);
        Assert.DoesNotContain(Key, failure.ToString());
        Assert.Equal(failure.Message, _health.Report.Message);
    }

    [Theory]
    [InlineData("")]
    [InlineData("<html>")]
    [InlineData("[1]")]
    [InlineData("""{"error":5,"reset_at":"soon"}""")]
    public async Task An_unreadable_refusal_is_still_an_answer(string body)
    {
        (_gmgn.Status, _gmgn.ErrorBody) = (HttpStatusCode.BadGateway, body);
        Assert.Equal(GmgnProblem.Unavailable, (await Fails(Connect())).Problem);
    }

    private static async Task<GmgnException> Fails(GmgnConnection connection) =>
        await Assert.ThrowsAsync<GmgnException>(() => connection.SendAsync<Answer>(Request, default));

    private GmgnConnection Connect(string? key = Key) => new(
        new HttpClient(_gmgn, disposeHandler: false) { BaseAddress = new Uri("https://gmgn.test") },
        new GmgnOptions { ApiKey = key }, new GmgnBudget(_clock), new GmgnCosts(), _pause, _health, _clock,
        NullLogger<GmgnConnection>.Instance);
}

public class RefusalTests
{
    [Theory]
    [InlineData("AUTH_TIMESTAMP_EXPIRED", GmgnProblem.ClockOff, true)]
    [InlineData("PLAN_UPGRADE_REQUIRED", GmgnProblem.PlanTooSmall, false)]
    [InlineData("PRO_PLAN_REQUIRED", GmgnProblem.PlanTooSmall, false)]
    [InlineData("AUTH_IP_BLOCKED", GmgnProblem.KeyRefused, true)]
    [InlineData("AUTH_INVALID", GmgnProblem.KeyRefused, true)]
    [InlineData("SOMETHING_NEW", GmgnProblem.Unavailable, false)]
    public void Each_error_has_its_own_meaning(string error, GmgnProblem problem, bool pauses)
    {
        var refusal = GmgnRefusal.Read(HttpStatusCode.Forbidden, null, $$"""{"error":"{{error}}"}""", Sample.Noon);
        Assert.Equal(problem, refusal.Problem);
        Assert.Equal(pauses, refusal.QuietUntil is not null);
    }

    [Theory]
    [InlineData("nonsense")]
    [InlineData("0")]
    [InlineData("99999999999")]
    [InlineData(null)]
    public void A_nonsense_reset_moment_means_five_minutes(string? reset) =>
        Assert.Equal(Sample.Noon.AddMinutes(5), GmgnRefusal.Read(HttpStatusCode.TooManyRequests, reset, "", Sample.Noon).QuietUntil);

    [Fact]
    public void The_reset_moment_can_also_be_in_the_body()
    {
        var at = Sample.Noon.AddSeconds(20).ToUnixTimeSeconds();
        Assert.Equal(Sample.Noon.AddSeconds(21), GmgnRefusal.Read(HttpStatusCode.TooManyRequests, null, $$"""{"reset_at":{{at}}}""", Sample.Noon).QuietUntil);
    }
}

public class BudgetTests
{
    private readonly FakeClock _clock = new();

    [Fact]
    public async Task Waits_for_the_refill_when_the_units_are_spent()
    {
        using var budget = new GmgnBudget(_clock);
        await Spend(budget, 5);
        Assert.Equal(Sample.Noon, _clock.Now);

        await Spend(budget, 4); // The Free plan refills 5 a second, and we count on 4.
        Assert.Equal(1, (_clock.Now - Sample.Noon).TotalSeconds, 0.01);
    }

    [Fact]
    public async Task Believes_GMGN_when_it_says_less_is_left()
    {
        using var budget = new GmgnBudget(_clock);
        await Spend(budget, 1, limit: 5, remaining: 0);
        await Spend(budget, 2);
        Assert.Equal(0.5, (_clock.Now - Sample.Noon).TotalSeconds, 0.01);
    }

    [Fact]
    public async Task A_bigger_plan_speeds_up_by_itself()
    {
        using var budget = new GmgnBudget(_clock);
        await Assert.ThrowsAsync<GmgnException>(() => Spend(budget, 10));
        await Spend(budget, 1, limit: 20, remaining: 0);
        await Spend(budget, 16);
        Assert.Equal(1, (_clock.Now - Sample.Noon).TotalSeconds, 0.01);
    }

    [Fact]
    public async Task Only_one_request_is_on_its_way_at_a_time()
    {
        using var budget = new GmgnBudget(_clock);
        var first = await budget.TakeTurnAsync(1, default);
        var second = budget.TakeTurnAsync(1, default);
        await Task.Delay(20);
        Assert.False(second.IsCompleted);
        first.Dispose();
        (await second.WaitAsync(TimeSpan.FromSeconds(5))).Dispose();
    }

    [Fact]
    public async Task Someone_who_gives_up_waiting_does_not_block_the_rest()
    {
        using var budget = new GmgnBudget(_clock);
        using var gaveUp = new CancellationTokenSource();
        var first = await budget.TakeTurnAsync(1, default);
        var second = budget.TakeTurnAsync(1, gaveUp.Token);
        await gaveUp.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => second);
        first.Dispose();
        await Spend(budget, 1).WaitAsync(TimeSpan.FromSeconds(5));
    }

    private static async Task Spend(GmgnBudget budget, int units, int? limit = null, int? remaining = null)
    {
        using var turn = await budget.TakeTurnAsync(units, default);
        turn.Learn(limit, remaining);
    }
}
