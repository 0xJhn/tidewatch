namespace TideWatch.Flow.Infrastructure.Gmgn;

/// <param name="Weight">What GMGN charges for this route, in units of the plan's budget. Measured, not copied from its documentation.</param>
public sealed record GmgnRequest(
    HttpMethod Method,
    string Path,
    int Weight,
    IReadOnlyDictionary<string, string> Query,
    object? Body = null)
{
    public static GmgnRequest Get(string path, int weight, params (string Name, string Value)[] query) =>
        new(HttpMethod.Get, path, weight, query.ToDictionary(q => q.Name, q => q.Value));

    public static GmgnRequest Post(string path, int weight, object body, params (string Name, string Value)[] query) =>
        new(HttpMethod.Post, path, weight, query.ToDictionary(q => q.Name, q => q.Value), body);
}
