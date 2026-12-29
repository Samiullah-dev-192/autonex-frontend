namespace AutoNex.Api.DataStructures;

public static class BubbleSort
{
    public static List<T> Sort<T>(IEnumerable<T> items, IComparer<T>? comparer = null)
    {
        ArgumentNullException.ThrowIfNull(items);
        comparer ??= Comparer<T>.Default;
        var result = items.ToList();

        for (var end = result.Count - 1; end > 0; end--)
        {
            var swapped = false;
            for (var index = 0; index < end; index++)
            {
                if (comparer.Compare(result[index], result[index + 1]) <= 0)
                {
                    continue;
                }

                (result[index], result[index + 1]) = (result[index + 1], result[index]);
                swapped = true;
            }

            if (!swapped)
            {
                break;
            }
        }

        return result;
    }
}
