namespace TideWatch.Flow.Application;

/// <summary>Remembers the newest items of a feed that only ever shows its last page. A newer copy replaces the older one.</summary>
public sealed class RecentItems<T>(Func<T, string> id, Func<T, DateTimeOffset> at, int most)
{
    private readonly Lock _gate = new();
    private Dictionary<string, T> _items = [];

    public void Merge(IEnumerable<T> items)
    {
        lock (_gate)
        {
            foreach (var item in items)
            {
                _items[id(item)] = item;
            }

            if (_items.Count > most)
            {
                _items = _items.OrderByDescending(i => at(i.Value)).Take(most).ToDictionary();
            }
        }
    }

    public IReadOnlyList<T> Newest()
    {
        lock (_gate)
        {
            return [.. _items.Values.OrderByDescending(at)];
        }
    }
}
