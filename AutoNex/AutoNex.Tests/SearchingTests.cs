using AutoNex.Api.DataStructures;
using Xunit;

namespace AutoNex.Tests;

public class SearchingTests
{
    [Fact]
    public void LinearSearchAll_FindsMatchingValuesInUnsortedInput()
    {
        var values = new[] { 4, 1, 3, 1, 2 };

        var matches = LinearSearching.LinearSearchAll(values, value => value == 1);

        Assert.Equal(new[] { 1, 1 }, matches);
    }

    [Fact]
    public void BinarySearch_FindsKeyAndReturnsMinusOneWhenMissing()
    {
        var values = new[] { 2, 5, 8, 11 };

        Assert.Equal(2, BinarySearching.BinarySearch(values, 8, value => value));
        Assert.Equal(-1, BinarySearching.BinarySearch(values, 7, value => value));
    }
}
