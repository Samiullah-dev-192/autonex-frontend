using AutoNex.Api.DataStructures;
using AutoNex.Api.Models;

namespace AutoNex.Api.Services;

public static class ServiceCatalog
{
    private static readonly List<ServiceItem> Items = MergeSort.Sort(
        new[]
        {
            new ServiceItem("general-service", "General service", "Standard workshop inspection and service.", 5000m)
        },
        Comparer<ServiceItem>.Create((left, right) => StringComparer.Ordinal.Compare(left.Id, right.Id)));

    public static List<ServiceItem> GetAll() => [.. Items];

    public static ServiceItem? FindById(string id)
    {
        var index = BinarySearching.BinarySearch(Items, id, service => service.Id, StringComparer.Ordinal);
        return index < 0 ? null : Items[index];
    }

    public static ServiceItem? FindByName(string name)
    {
        var index = LinearSearching.LinearSearch(Items, service =>
            string.Equals(service.Name, name, StringComparison.OrdinalIgnoreCase));
        return index < 0 ? null : Items[index];
    }
}
