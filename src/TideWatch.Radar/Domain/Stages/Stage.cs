using System.Text.Json.Serialization;

namespace TideWatch.Radar.Domain.Stages;

[JsonConverter(typeof(JsonStringEnumConverter<Stage>))]
public enum Stage
{
    Quiet,
    OneCoin,
    Heating,
    Early,
    Fading,
    Steady,
}
