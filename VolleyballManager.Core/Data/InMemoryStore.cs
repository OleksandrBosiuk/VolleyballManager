using System.Collections;
using VolleyballManager.Core.Models;

namespace VolleyballManager.Core.Data;

/// <summary>
/// One "table" kept in memory: a list that gives every new row the next Id.
/// Works like a database table, but the data is lost when the app closes.
/// (A later step replaces this with a local SQLite database.)
/// </summary>
public class InMemoryTable<T> : IEnumerable<T> where T : class
{
    private readonly List<T> _rows = new();
    private readonly Func<T, int> _getId;
    private readonly Action<T, int> _setId;
    private int _nextId = 1;

    public InMemoryTable(Func<T, int> getId, Action<T, int> setId)
    {
        _getId = getId;
        _setId = setId;
    }

    public void Add(T row)
    {
        _setId(row, _nextId++);
        _rows.Add(row);
    }

    public void AddRange(params T[] rows)
    {
        foreach (var row in rows)
        {
            Add(row);
        }
    }

    public void Remove(T row) => _rows.Remove(row);

    public void RemoveRange(IEnumerable<T> rows)
    {
        foreach (var row in rows.ToList())
        {
            _rows.Remove(row);
        }
    }

    public T? Find(int id) => _rows.FirstOrDefault(r => _getId(r) == id);

    public IEnumerator<T> GetEnumerator() => _rows.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}

/// <summary>All tables of the application.</summary>
public class InMemoryStore
{
    public InMemoryTable<Player> Players { get; } = new(p => p.Id, (p, id) => p.Id = id);
    public InMemoryTable<Team> Teams { get; } = new(t => t.Id, (t, id) => t.Id = id);
    public InMemoryTable<VolleyEvent> Events { get; } = new(e => e.Id, (e, id) => e.Id = id);
    public InMemoryTable<Attendance> Attendances { get; } = new(a => a.Id, (a, id) => a.Id = id);
    public InMemoryTable<Registration> Registrations { get; } = new(r => r.Id, (r, id) => r.Id = id);
}
