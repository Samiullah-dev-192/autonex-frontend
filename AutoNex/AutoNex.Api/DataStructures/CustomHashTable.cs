namespace AutoNex.Api.DataStructures;

public sealed class CustomHashTable<TKey, TValue> where TKey : notnull
{
    private const double MaxLoadFactor = 0.75;
    private readonly IEqualityComparer<TKey> _comparer;
    private List<Entry>[] _buckets;

    public CustomHashTable(int capacity = 8, IEqualityComparer<TKey>? comparer = null)
    {
        if (capacity <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(capacity), "Capacity must be greater than zero.");
        }

        _comparer = comparer ?? EqualityComparer<TKey>.Default;
        _buckets = CreateBuckets(capacity);
    }

    public int Count { get; private set; }

    public TValue this[TKey key]
    {
        get
        {
            if (TryGetValue(key, out var value))
            {
                return value;
            }

            throw new KeyNotFoundException("The specified key was not found in the hash table.");
        }
    }

    public void Add(TKey key, TValue value)
    {
        ArgumentNullException.ThrowIfNull(key);
        var bucket = _buckets[GetBucketIndex(key, _buckets.Length)];

        foreach (var entry in bucket)
        {
            if (_comparer.Equals(entry.Key, key))
            {
                throw new ArgumentException("An item with the same key has already been added.", nameof(key));
            }
        }

        bucket.Add(new Entry(key, value));
        Count++;

        if ((double)Count / _buckets.Length > MaxLoadFactor)
        {
            Resize();
        }
    }

    public bool TryGetValue(TKey key, out TValue value)
    {
        ArgumentNullException.ThrowIfNull(key);
        var bucket = _buckets[GetBucketIndex(key, _buckets.Length)];

        foreach (var entry in bucket)
        {
            if (_comparer.Equals(entry.Key, key))
            {
                value = entry.Value;
                return true;
            }
        }

        value = default!;
        return false;
    }

    private void Resize()
    {
        var newBuckets = CreateBuckets(checked(_buckets.Length * 2));
        foreach (var bucket in _buckets)
        {
            foreach (var entry in bucket)
            {
                newBuckets[GetBucketIndex(entry.Key, newBuckets.Length)].Add(entry);
            }
        }

        _buckets = newBuckets;
    }

    private int GetBucketIndex(TKey key, int capacity)
    {
        var hashCode = unchecked((uint)_comparer.GetHashCode(key));
        return (int)(hashCode % (uint)capacity);
    }

    private static List<Entry>[] CreateBuckets(int capacity)
    {
        var buckets = new List<Entry>[capacity];
        for (var index = 0; index < buckets.Length; index++)
        {
            buckets[index] = new List<Entry>();
        }

        return buckets;
    }

    private sealed record Entry(TKey Key, TValue Value);
}
