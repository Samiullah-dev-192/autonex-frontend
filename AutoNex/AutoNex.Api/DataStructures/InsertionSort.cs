namespace AutoNex.Api.DataStructures;

public static class InsertionSort
{
    public static List<T> Sort<T>(IEnumerable<T> items, IComparer<T>? comparer = null)
    {
        ArgumentNullException.ThrowIfNull(items);
        comparer ??= Comparer<T>.Default;
        var result = items.ToList();

        for (var index = 1; index < result.Count; index++)
        {
            var current = result[index];
            var position = index - 1;
            while (position >= 0 && comparer.Compare(result[position], current) > 0)
            {
                result[position + 1] = result[position];
                position--;
            }

            result[position + 1] = current;
        }

        return result;
    }
}
