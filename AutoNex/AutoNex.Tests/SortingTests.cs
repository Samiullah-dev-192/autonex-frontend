using AutoNex.Api.DataStructures;
using Xunit;

namespace AutoNex.Tests;

public class SortingTests
{
    [Fact]
    public void BubbleSort_ReturnsValuesInAscendingOrder()
    {
        Assert.Equal(new[] { 1, 2, 4, 5 }, BubbleSort.Sort(new[] { 5, 1, 4, 2 }));
    }

    [Fact]
    public void InsertionSort_ReturnsValuesInAscendingOrder()
    {
        Assert.Equal(new[] { 1, 2, 4, 5 }, InsertionSort.Sort(new[] { 5, 1, 4, 2 }));
    }

    [Fact]
    public void MergeSort_ReturnsValuesInAscendingOrder()
    {
        Assert.Equal(new[] { 1, 2, 4, 5 }, MergeSort.Sort(new[] { 5, 1, 4, 2 }));
    }
}
