namespace AutoNex.Api.DataStructures;

public sealed class CustomQueue<T> where T : notnull
{
    private T?[] _items = new T?[8];
    private int _head;

    public int Count { get; private set; }

    public bool IsEmpty => Count == 0;

    public void Enqueue(T item)
    {
        ArgumentNullException.ThrowIfNull(item);
        if (Count == _items.Length)
        {
            Resize(_items.Length * 2);
        }

        _items[(_head + Count) % _items.Length] = item;
        Count++;
    }

    public T Dequeue()
    {
        if (IsEmpty)
        {
            throw new InvalidOperationException("The queue is empty.");
        }

        var item = _items[_head]!;
        _items[_head] = default;
        _head = (_head + 1) % _items.Length;
        Count--;
        if (_items.Length > 8 && Count <= _items.Length / 4)
        {
            Resize(Math.Max(8, _items.Length / 2));
        }

        return item;
    }

    public T Peek()
    {
        if (IsEmpty)
        {
            throw new InvalidOperationException("The queue is empty.");
        }

        return _items[_head]!;
    }

    public List<T> ToList()
    {
        var result = new List<T>(Count);
        for (var index = 0; index < Count; index++)
        {
            result.Add(_items[(_head + index) % _items.Length]!);
        }

        return result;
    }

    private void Resize(int capacity)
    {
        var resized = new T?[capacity];
        for (var index = 0; index < Count; index++)
        {
            resized[index] = _items[(_head + index) % _items.Length];
        }

        _items = resized;
        _head = 0;
    }
}
