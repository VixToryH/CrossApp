namespace Core.Storage;

using Core.Abstractions;
using Core.Domain;

public sealed class InMemoryLibraryStore(IEnumerable<BookCopy>? seed = null) : ILibraryStore
{
    private readonly object _sync = new();
    private readonly Dictionary<string, BookCopy> _items =
        (seed ?? []).ToDictionary(p => p.Id, StringComparer.OrdinalIgnoreCase);

    public IReadOnlyList<BookCopy> Find(Func<BookCopy, bool> predicate)
    {
        lock (_sync)
        {
            return _items.Values.Where(predicate).ToList();
        }
    }

    public IReadOnlyList<BookCopy> List()
    {
        lock (_sync)
        {
            return _items.Values.ToList();
        }
    }

    public BookCopy? GetById(string id)
    {
        lock (_sync)
        {
            return _items.GetValueOrDefault(id);
        }
    }

    public void Add(BookCopy item)
    {
        ArgumentNullException.ThrowIfNull(item);

        lock (_sync)
        {
            if (_items.ContainsKey(item.Id))
                throw new InvalidOperationException($"Запис з id={item.Id} вже існує.");

            _items.Add(item.Id, item);
        }
    }

    public void Update(BookCopy item)
    {
        ArgumentNullException.ThrowIfNull(item);

        lock (_sync)
        {
            _items[item.Id] = item;
        }
    }

    public bool Remove(string id)
    {
        lock (_sync)
        {
            return _items.Remove(id);
        }
    }
}