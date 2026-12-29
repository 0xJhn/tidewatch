using TideWatch.Radar.Application.Queries;

namespace TideWatch.Radar.Application;

/// <summary>Everyone watching the radar. The method names are the SignalR message names, hence the casing.</summary>
public interface IRadarClient
{
    Task radarUpdated(RadarView radar);
    Task signalRaised(SignalView signal);
}
