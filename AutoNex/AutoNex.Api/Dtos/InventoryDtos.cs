namespace AutoNex.Api.Dtos;

public static class InventoryDtos
{
    public sealed record InventoryItemRequest(
        string Name,
        string? Description,
        decimal Price,
        int Quantity,
        decimal? UnitCost,
        bool IsActive = true);

    public sealed record InventoryItemUpdateRequest(
        string Name,
        string? Description,
        decimal Price,
        bool IsActive = true,
        decimal? OpeningUnitCost = null);

    public sealed record InventoryRestockRequest(int Quantity, decimal UnitCost, DateTime? PurchasedAt);

    public sealed record InventoryItemResponse(
        Guid Id,
        string Name,
        string Description,
        decimal Price,
        decimal AverageCost,
        int Quantity,
        bool IsActive,
        DateTime UpdatedAt);

    public sealed record CatalogItemResponse(
        Guid Id,
        string Name,
        string Description,
        decimal Price,
        int Quantity,
        bool IsActive,
        DateTime UpdatedAt);
}
