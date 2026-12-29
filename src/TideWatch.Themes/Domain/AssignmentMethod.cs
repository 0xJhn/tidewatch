using System.Text.Json.Serialization;

namespace TideWatch.Themes.Domain;

/// <summary>How a token got its theme. Unsorted tokens carry Keyword: the keywords were tried and none fit.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<AssignmentMethod>))]
public enum AssignmentMethod
{
    SourceHint,
    Keyword,
    Copilot,
    Manual,
}
