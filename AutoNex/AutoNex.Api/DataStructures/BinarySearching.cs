namespace AutoNex.Api.DataStructures;

public static class BinarySearching
{
    public static int BinarySearch<T, TKey>(
        IReadOnlyList<T> sortedItems,
        TKey target,
        Func<T, TKey> keySelector,
        IComparer<TKey>? comparer = null)
    {
        ArgumentNullException.ThrowIfNull(sortedItems);
        ArgumentNullException.ThrowIfNull(keySelector);
        comparer ??= Comparer<TKey>.Default;

        var low = 0;
        var high = sortedItems.Count - 1;
        while (low <= high)
        {
            var middle = low + ((high - low) / 2);
            var comparison = comparer.Compare(keySelector(sortedItems[middle]), target);
            if (comparison == 0)
            {
                return middle;
            }

            if (comparison < 0)
            {
                low = middle + 1;
            }
            else
            {
                high = middle - 1;
            }
        }

        return -1;
    }
}
