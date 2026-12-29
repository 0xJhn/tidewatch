using System.Net;
using System.Text.Json;

namespace TideWatch.Flow.Infrastructure.Gmgn;

/// <summary>Works out what a refused request means, and how long everyone should stay quiet because of it.</summary>
/// <param name="QuietUntil">Null when only this one request was the problem.</param>
/// <param name="Cost">What the request would have cost, when GMGN says so.</param>
public sealed record GmgnRefusal(GmgnProblem Problem, string Message, DateTimeOffset? QuietUntil, int? Cost = null)
{
    private static readonly TimeSpan UnknownBan = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan BadKey = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan BadClock = TimeSpan.FromMinutes(1);

    public static GmgnRefusal Read(HttpStatusCode status, string? resetHeader, string body, DateTimeOffset now)
    {
        var (error, resetAt, cost) = ReadBody(body);
        if (status == HttpStatusCode.TooManyRequests)
        {
            var until = ResetMoment(resetHeader, resetAt, now);
            return new(GmgnProblem.Paused, $"GMGN's rate limit was reached. Everything waits until {until:HH:mm:ss} UTC.", until, cost);
        }

        return error switch
        {
            "AUTH_TIMESTAMP_EXPIRED" => new(GmgnProblem.ClockOff,
                "This computer's clock is more than 5 seconds off, so GMGN refuses it. Sync the clock in Windows settings.", now + BadClock),
            "PLAN_UPGRADE_REQUIRED" or "PRO_PLAN_REQUIRED" => new(GmgnProblem.PlanTooSmall,
                "Your GMGN plan doesn't include this request.", null),
            "AUTH_IP_BLOCKED" => new(GmgnProblem.KeyRefused,
                "Your GMGN key only allows certain IP addresses, and this computer isn't one of them.", now + BadKey),
            "AUTH_KEY_INVALID" or "AUTH_INVALID" => new(GmgnProblem.KeyRefused,
                "GMGN doesn't accept this key. Create a new one and store it again.", now + BadKey),
            _ => new(GmgnProblem.Unavailable, $"GMGN answered with an error ({(int)status}).", null),
        };
    }

    private static DateTimeOffset ResetMoment(string? header, long? fromBody, DateTimeOffset now)
    {
        var seconds = long.TryParse(header, out var parsed) ? parsed : fromBody;
        var latest = now + TimeSpan.FromHours(1);
        // One second extra, because the reset moment is rounded down. A nonsense value must not silence us for years.
        return seconds is > 0 && seconds < latest.ToUnixTimeSeconds() && seconds >= now.ToUnixTimeSeconds()
            ? DateTimeOffset.FromUnixTimeSeconds(seconds.Value + 1)
            : now + UnknownBan;
    }

    private static (string? Error, long? ResetAt, int? Cost) ReadBody(string body)
    {
        try
        {
            using var json = JsonDocument.Parse(body);
            var root = json.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                return default;
            }

            var error = root.TryGetProperty("error", out var e) && e.ValueKind == JsonValueKind.String ? e.GetString() : null;
            long? reset = root.TryGetProperty("reset_at", out var r) && r.TryGetInt64(out var at) ? at : null;
            int? cost = root.TryGetProperty("weight", out var w) && w.TryGetInt32(out var units) && units > 0 ? units : null;
            return (error, reset, cost);
        }
        catch (Exception exception) when (exception is JsonException or InvalidOperationException)
        {
            return default;
        }
    }
}
