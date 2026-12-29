using Microsoft.AspNetCore.SignalR;
using TideWatch.Radar.Application;

namespace TideWatch.Radar.Infrastructure;

/// <summary>Only pushes. Clients have nothing to call.</summary>
public sealed class RadarHub : Hub<IRadarClient>;
