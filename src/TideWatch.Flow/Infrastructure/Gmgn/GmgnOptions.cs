namespace TideWatch.Flow.Infrastructure.Gmgn;

/// <summary>Bound to the "Gmgn" configuration section. The key comes from user secrets or a Kubernetes Secret, never from a file in the repository.</summary>
public sealed class GmgnOptions
{
    public const string Section = "Gmgn";

    public string? ApiKey { get; init; }
    public string BaseUrl { get; init; } = "https://openapi.gmgn.ai";

    public bool HasKey => !string.IsNullOrWhiteSpace(ApiKey);
}
