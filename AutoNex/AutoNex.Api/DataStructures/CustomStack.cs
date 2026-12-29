namespace AutoNex.Api.DataStructures;

public sealed class CustomStack<T> where T : notnull
{
    private readonly List<T> _items = [];

    public int Count => _items.Count;

    public bool IsEmpty => _items.Count == 0;

    public void Push(T item)
    {
        ArgumentNullException.ThrowIfNull(item);
        _items.Add(item);
    }

    public T Pop()
    {
        if (IsEmpty)
        {
            throw new InvalidOperationException("The stack is empty.");
        }

        var lastIndex = _items.Count - 1;
        var item = _items[lastIndex];
        _items.RemoveAt(lastIndex);
        return item;
    }

    public T Peek()
    {
        if (IsEmpty)
        {
            throw new InvalidOperationException("The stack is empty.");
        }

        return _items[^1];
    }

    public IReadOnlyList<T> ToArray()
    {
        var result = new T[_items.Count];
        for (var index = 0; index < _items.Count; index++)
        {
            result[index] = _items[_items.Count - index - 1];
        }

        return result;
    }
}
