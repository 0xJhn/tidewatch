using System.Net;
using TideWatch.ServiceDefaults.Http;

namespace TideWatch.ServiceDefaults.Tests;

public class RetryAfterTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(null, null)]
    [InlineData("0", null)]
    [InlineData("30", 30)]
    [InlineData("Thu, 01 Jan 2026 12:00:20 GMT", 20)]
    [InlineData("Thu, 01 Jan 2026 11:00:00 GMT", null)]
    public void Only_a_real_wait_counts(string? header, int? seconds)
    {
        using var response = new HttpResponseMessage(HttpStatusCode.TooManyRequests);
        if (header is not null)
        {
            response.Headers.Add("Retry-After", header);
        }

        Assert.Equal(seconds, RetryAfter.Read(response, Now)?.TotalSeconds);
    }

    [Fact]
    public void Without_a_response_there_is_nothing_to_wait_for() => Assert.Null(RetryAfter.Read(null, Now));
}
