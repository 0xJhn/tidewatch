namespace TideWatch.Flow.Domain.Coins;

public sealed record Candle(DateTimeOffset At, decimal Open, decimal High, decimal Low, decimal Close, decimal VolumeUsd);
