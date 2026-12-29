using AutoNex.Api.DataStructures;
using Xunit;

namespace AutoNex.Tests;

public class PriorityQueueTests
{
    [Fact]
    public void Dequeue_ReturnsItemsInAscendingPriorityOrder()
    {
        var queue = new CustomPriorityQueue<int>(Comparer<int>.Default);
        queue.Enqueue(8);
        queue.Enqueue(2);
        queue.Enqueue(5);

        Assert.Equal(2, queue.Dequeue());
        Assert.Equal(5, queue.Dequeue());
        Assert.Equal(8, queue.Dequeue());
        Assert.True(queue.IsEmpty);
    }

    [Fact]
    public void Peek_DoesNotRemoveTheHighestPriorityItem()
    {
        var queue = new CustomPriorityQueue<int>(Comparer<int>.Default);
        queue.Enqueue(3);
        queue.Enqueue(1);

        Assert.Equal(1, queue.Peek());
        Assert.Equal(2, queue.Count);
    }

    [Fact]
    public void Dequeue_ThrowsWhenQueueIsEmpty()
    {
        var queue = new CustomPriorityQueue<int>(Comparer<int>.Default);

        Assert.Throws<InvalidOperationException>(() => queue.Dequeue());
    }
}
