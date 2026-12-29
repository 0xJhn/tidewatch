using System.Collections.Concurrent;
using TideWatch.Flow.Domain.Coins;

namespace TideWatch.Flow.Application;

public sealed record Board(DateTimeOffset At, IReadOnlyList<Coin> Coins);

/// <summary>
/// The latest version of every coin list. Kept in memory on purpose: a list is replaced within seconds
/// and is worthless when it's old, so there is nothing to store.
/// </summary>
public sealed class LiveBoards(TimeProvider clock)
{
    public const string Searched = "searched";
    public const string New = "new";
    public const string Graduating = "graduating";
    public const string Graduated = "graduated";
    public const string Hour = "1h";
    public static readonly IReadOnlyList<string> Windows = ["5m", Hour, "6h", "24h"];

    private readonly ConcurrentDictionary<string, Board> _boards = new();

    public void Replace(string name, IReadOnlyList<Coin> coins) => _boards[name] = new Board(clock.GetUtcNow(), coins);

    public Board? Find(string name) => _boards.GetValueOrDefault(name);

    public IReadOnlyList<Coin> CoinsOf(string name) => Find(name)?.Coins ?? [];

    /// <summary>Every coin on any list, with the freshest facts about each.</summary>
    public IReadOnlyDictionary<string, Coin> All() =>
        _boards.Values.OrderByDescending(b => b.At).SelectMany(b => b.Coins)
            .DistinctBy(c => c.Address).ToDictionary(c => c.Address);
}
