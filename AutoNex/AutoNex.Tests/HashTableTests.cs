using AutoNex.Api.DataStructures;
using Xunit;

namespace AutoNex.Tests;

public class HashTableTests
{
    [Fact]
    public void TryGetValue_FindsEntriesThatShareAHashBucket()
    {
        var table = new CustomHashTable<string, int>(capacity: 2, comparer: new ConstantHashComparer());
        table.Add("first", 10);
        table.Add("second", 20);

        Assert.True(table.TryGetValue("first", out var firstValue));
        Assert.Equal(10, firstValue);
        Assert.Equal(20, table["second"]);
        Assert.False(table.TryGetValue("missing", out _));
    }

    [Fact]
    public void Add_ResizesAndKeepsExistingEntries()
    {
        var table = new CustomHashTable<int, string>(capacity: 2);

        for (var value = 0; value < 20; value++)
        {
            table.Add(value, $"value-{value}");
        }

        Assert.Equal(20, table.Count);
        for (var value = 0; value < 20; value++)
        {
            Assert.Equal($"value-{value}", table[value]);
        }
    }

    [Fact]
    public void Add_ThrowsWhenKeyAlreadyExists()
    {
        var table = new CustomHashTable<string, int>();
        table.Add("duplicate", 1);

        Assert.Throws<ArgumentException>(() => table.Add("duplicate", 2));
    }

    private sealed class ConstantHashComparer : IEqualityComparer<string>
    {
        public bool Equals(string? left, string? right) => StringComparer.Ordinal.Equals(left, right);

        public int GetHashCode(string value) => 1;
    }
}
