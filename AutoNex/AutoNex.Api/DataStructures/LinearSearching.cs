namespace AutoNex.Api.DataStructures;

public static class LinearSearching
{
    public static int LinearSearch<T>(IReadOnlyList<T> items, Predicate<T> matches)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(matches);

        for (var index = 0; index < items.Count; index++)
        {
            if (matches(items[index]))
            {
                return index;
            }
        }

        return -1;
    }

    public static List<T> LinearSearchAll<T>(IReadOnlyList<T> items, Predicate<T> matches)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(matches);

        var result = new List<T>();
        for (var index = 0; index < items.Count; index++)
        {
            if (matches(items[index]))
            {
                result.Add(items[index]);
            }
        }

        return result;
    }
}
