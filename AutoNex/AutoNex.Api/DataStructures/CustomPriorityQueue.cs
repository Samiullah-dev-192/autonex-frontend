namespace AutoNex.Api.DataStructures;

public sealed class CustomPriorityQueue<T> where T : notnull
{
    private readonly List<T> _items = [];
    private readonly IComparer<T> _comparer;

    public CustomPriorityQueue(IComparer<T> comparer)
    {
        _comparer = comparer ?? throw new ArgumentNullException(nameof(comparer));
    }

    public int Count => _items.Count;

    public bool IsEmpty => _items.Count == 0;

    public void Enqueue(T item)
    {
        _items.Add(item);
        SiftUp(_items.Count - 1);
    }

    public T Dequeue()
    {
        if (_items.Count == 0)
        {
            throw new InvalidOperationException("The priority queue is empty.");
        }

        var first = _items[0];
        var lastIndex = _items.Count - 1;
        _items[0] = _items[lastIndex];
        _items.RemoveAt(lastIndex);
        if (_items.Count > 0)
        {
            SiftDown(0);
        }

        return first;
    }

    public T Peek()
    {
        if (_items.Count == 0)
        {
            throw new InvalidOperationException("The priority queue is empty.");
        }

        return _items[0];
    }

    private void SiftUp(int index)
    {
        while (index > 0)
        {
            var parent = (index - 1) / 2;
            if (_comparer.Compare(_items[index], _items[parent]) >= 0)
            {
                return;
            }

            Swap(index, parent);
            index = parent;
        }
    }

    private void SiftDown(int index)
    {
        while (true)
        {
            var left = (index * 2) + 1;
            var right = left + 1;
            var smallest = index;
            if (left < _items.Count && _comparer.Compare(_items[left], _items[smallest]) < 0)
            {
                smallest = left;
            }

            if (right < _items.Count && _comparer.Compare(_items[right], _items[smallest]) < 0)
            {
                smallest = right;
            }

            if (smallest == index)
            {
                return;
            }

            Swap(index, smallest);
            index = smallest;
        }
    }

    private void Swap(int first, int second)
    {
        (_items[first], _items[second]) = (_items[second], _items[first]);
    }
}
