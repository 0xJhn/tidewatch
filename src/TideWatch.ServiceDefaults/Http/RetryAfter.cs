namespace TideWatch.ServiceDefaults.Http;

/// <summary>Reads how long a provider asks us to wait.</summary>
public static class RetryAfter
{
    /// <summary>
    /// Null when it asks for no real wait. GeckoTerminal refuses with "0 seconds", and obeying that
    /// would spend every retry at once, so the caller should use its own back-off then.
    /// </summary>
    public static TimeSpan? Read(HttpResponseMessage? response, DateTimeOffset now)
    {
        var asked = response?.Headers.RetryAfter;
        var wait = asked?.Delta ?? asked?.Date - now;
        return wait > TimeSpan.Zero ? wait : null;
    }
}
