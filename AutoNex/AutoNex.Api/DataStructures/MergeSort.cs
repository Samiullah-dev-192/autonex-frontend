namespace AutoNex.Api.DataStructures;

public static class MergeSort
{
    public static List<T> Sort<T>(IEnumerable<T> items, IComparer<T>? comparer = null)
    {
        ArgumentNullException.ThrowIfNull(items);
        comparer ??= Comparer<T>.Default;
        var values = items.ToList();
        if (values.Count < 2)
        {
            return values;
        }

        var buffer = new T[values.Count];
        SortRange(values, buffer, 0, values.Count - 1, comparer);
        return values;
    }

    private static void SortRange<T>(
        List<T> values,
        T[] buffer,
        int left,
        int right,
        IComparer<T> comparer)
    {
        if (left >= right)
        {
            return;
        }

        var middle = left + ((right - left) / 2);
        SortRange(values, buffer, left, middle, comparer);
        SortRange(values, buffer, middle + 1, right, comparer);
        Merge(values, buffer, left, middle, right, comparer);
    }

    private static void Merge<T>(
        List<T> values,
        T[] buffer,
        int left,
        int middle,
        int right,
        IComparer<T> comparer)
    {
        var first = left;
        var second = middle + 1;
        var output = left;

        while (first <= middle && second <= right)
        {
            buffer[output++] = comparer.Compare(values[first], values[second]) <= 0
                ? values[first++]
                : values[second++];
        }

        while (first <= middle)
        {
            buffer[output++] = values[first++];
        }

        while (second <= right)
        {
            buffer[output++] = values[second++];
        }

        for (var index = left; index <= right; index++)
        {
            values[index] = buffer[index];
        }
    }
}
