using System.Collections;

namespace AutoNex.Api.DataStructures;

public sealed class SinglyLinkedList<T> : IEnumerable<T>
{
    private sealed class Node(T value)
    {
        public T Value { get; } = value;
        public Node? Next { get; set; }
    }

    private Node? _head;
    private Node? _tail;

    public int Count { get; private set; }

    public bool IsEmpty => Count == 0;

    public void AddFirst(T value)
    {
        var node = new Node(value) { Next = _head };
        _head = node;
        _tail ??= node;
        Count++;
    }

    public void AddLast(T value)
    {
        var node = new Node(value);
        if (_tail is null)
        {
            _head = node;
        }
        else
        {
            _tail.Next = node;
        }

        _tail = node;
        Count++;
    }

    public T RemoveFirst()
    {
        if (_head is null)
        {
            throw new InvalidOperationException("The linked list is empty.");
        }

        var value = _head.Value;
        _head = _head.Next;
        Count--;
        if (_head is null)
        {
            _tail = null;
        }

        return value;
    }

    public int FindIndex(Predicate<T> matches)
    {
        ArgumentNullException.ThrowIfNull(matches);
        var index = 0;
        for (var node = _head; node is not null; node = node.Next)
        {
            if (matches(node.Value))
            {
                return index;
            }

            index++;
        }

        return -1;
    }

    public bool Remove(T value, IEqualityComparer<T>? comparer = null)
    {
        comparer ??= EqualityComparer<T>.Default;
        Node? previous = null;
        var current = _head;
        while (current is not null)
        {
            if (comparer.Equals(current.Value, value))
            {
                if (previous is null)
                {
                    _head = current.Next;
                }
                else
                {
                    previous.Next = current.Next;
                }

                if (ReferenceEquals(_tail, current))
                {
                    _tail = previous;
                }

                Count--;
                return true;
            }

            previous = current;
            current = current.Next;
        }

        return false;
    }

    public List<T> ToList()
    {
        var result = new List<T>(Count);
        foreach (var item in this)
        {
            result.Add(item);
        }

        return result;
    }

    public IEnumerator<T> GetEnumerator()
    {
        for (var node = _head; node is not null; node = node.Next)
        {
            yield return node.Value;
        }
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
