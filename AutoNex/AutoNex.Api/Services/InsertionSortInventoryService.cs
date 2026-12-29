using AutoNex.Api.Data;
using AutoNex.Api.DataStructures;
using AutoNex.Api.Dtos;
using AutoNex.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace AutoNex.Api.Services;

public class InventoryService
{
    private readonly AppDbContext _db;
    private readonly UndoService _undo;

    public InventoryService(AppDbContext db, UndoService undo)
    {
        _db = db;
        _undo = undo;
    }

    public async Task<IReadOnlyList<InventoryDtos.InventoryItemResponse>> GetAllAsync(
        CancellationToken cancellationToken)
    {
        var items = await _db.InventoryItems
            .AsNoTracking()
            .OrderBy(item => item.Name)
            .ToListAsync(cancellationToken);
        return items.Select(ToResponse).ToList();
    }

    public async Task<IReadOnlyList<InventoryDtos.CatalogItemResponse>> GetCatalogAsync(
        CancellationToken cancellationToken)
    {
        var items = await _db.InventoryItems
            .AsNoTracking()
            .Where(item => item.IsActive)
            .ToListAsync(cancellationToken);
        var sortedItems = InsertionSort.Sort(items, Comparer<InventoryItem>.Create((left, right) =>
        {
            var priceOrder = left.Price.CompareTo(right.Price);
            return priceOrder != 0
                ? priceOrder
                : StringComparer.OrdinalIgnoreCase.Compare(left.Name, right.Name);
        }));
        return sortedItems.Select(item => new InventoryDtos.CatalogItemResponse(
            item.Id,
            item.Name,
            item.Description,
            item.Price,
            item.Quantity,
            item.IsActive,
            item.UpdatedAt)).ToList();
    }

    public async Task<OperationResult<InventoryDtos.InventoryItemResponse>> CreateAsync(
        InventoryDtos.InventoryItemRequest request,
        CancellationToken cancellationToken)
    {
        var validationError = ValidateCreate(request);
        if (validationError is not null)
        {
            return Failure<InventoryDtos.InventoryItemResponse>(validationError, StatusCodes.Status400BadRequest);
        }

        var name = request.Name.Trim();
        if (await _db.InventoryItems.AnyAsync(item => item.Name == name, cancellationToken))
        {
            return Failure<InventoryDtos.InventoryItemResponse>(
                "An inventory item with that name already exists.",
                StatusCodes.Status409Conflict);
        }

        var item = new InventoryItem
        {
            Name = name,
            Description = request.Description?.Trim() ?? "",
            Price = request.Price,
            Quantity = request.Quantity,
            AverageCost = request.Quantity > 0 ? request.UnitCost!.Value : 0m,
            IsActive = request.IsActive
        };
        _db.InventoryItems.Add(item);
        if (request.Quantity > 0)
        {
            _db.InventoryPurchases.Add(CreatePurchase(
                item,
                request.Quantity,
                request.UnitCost!.Value,
                item.CreatedAt));
        }

        await _db.SaveChangesAsync(cancellationToken);
        return OperationResult<InventoryDtos.InventoryItemResponse>.Success(ToResponse(item));
    }

    public async Task<OperationResult<InventoryDtos.InventoryItemResponse>> UpdateAsync(
        Guid id,
        InventoryDtos.InventoryItemUpdateRequest request,
        CancellationToken cancellationToken)
    {
        var validationError = ValidateDetails(request.Name, request.Description, request.Price);
        if (validationError is not null)
        {
            return Failure<InventoryDtos.InventoryItemResponse>(validationError, StatusCodes.Status400BadRequest);
        }

        var item = await _db.InventoryItems.SingleOrDefaultAsync(
            candidate => candidate.Id == id,
            cancellationToken);
        if (item is null)
        {
            return Failure<InventoryDtos.InventoryItemResponse>(
                "Inventory item was not found.",
                StatusCodes.Status404NotFound);
        }

        var name = request.Name.Trim();
        if (await _db.InventoryItems.AnyAsync(
            candidate => candidate.Id != id && candidate.Name == name,
            cancellationToken))
        {
            return Failure<InventoryDtos.InventoryItemResponse>(
                "An inventory item with that name already exists.",
                StatusCodes.Status409Conflict);
        }

        var before = new UndoService.InventoryMetadataSnapshot(item.Name, item.Description, item.Price, item.IsActive);
        if (request.OpeningUnitCost is not null)
        {
            if (request.OpeningUnitCost is <= 0 or > 1_000_000)
            {
                return Failure<InventoryDtos.InventoryItemResponse>(
                    "Opening stock cost must be greater than zero and no more than 1,000,000.",
                    StatusCodes.Status400BadRequest);
            }
            if (item.Quantity < 1 || item.AverageCost != 0)
            {
                return Failure<InventoryDtos.InventoryItemResponse>(
                    "Opening cost can only be set for existing stock that has not yet been costed.",
                    StatusCodes.Status409Conflict);
            }

            item.AverageCost = request.OpeningUnitCost.Value;
        }

        item.Name = name;
        item.Description = request.Description?.Trim() ?? "";
        item.Price = request.Price;
        item.IsActive = request.IsActive;
        item.UpdatedAt = DateTime.UtcNow;
        var after = new UndoService.InventoryMetadataSnapshot(item.Name, item.Description, item.Price, item.IsActive);
        if (before != after)
        {
            _undo.RecordInventoryMetadata(id, before, after, $"Updated inventory item: {item.Name}.");
        }

        await _db.SaveChangesAsync(cancellationToken);
        return OperationResult<InventoryDtos.InventoryItemResponse>.Success(ToResponse(item));
    }

    public async Task<OperationResult<InventoryDtos.InventoryItemResponse>> RestockAsync(
        Guid id,
        InventoryDtos.InventoryRestockRequest request,
        CancellationToken cancellationToken)
    {
        if (request.Quantity is < 1 or > 1_000_000 ||
            request.UnitCost is <= 0 or > 1_000_000 ||
            request.PurchasedAt > DateTime.UtcNow.AddDays(1))
        {
            return Failure<InventoryDtos.InventoryItemResponse>(
                "Enter a positive quantity and unit cost, and a purchase date that is not in the future.",
                StatusCodes.Status400BadRequest);
        }

        var item = await _db.InventoryItems.SingleOrDefaultAsync(
            candidate => candidate.Id == id,
            cancellationToken);
        if (item is null)
        {
            return Failure<InventoryDtos.InventoryItemResponse>(
                "Inventory item was not found.",
                StatusCodes.Status404NotFound);
        }
        if (item.Quantity + request.Quantity > 1_000_000)
        {
            return Failure<InventoryDtos.InventoryItemResponse>(
                "The resulting stock quantity exceeds the supported limit.",
                StatusCodes.Status400BadRequest);
        }
        if (item.Quantity > 0 && item.AverageCost == 0)
        {
            return Failure<InventoryDtos.InventoryItemResponse>(
                "Set the average purchase cost for existing stock before recording another purchase.",
                StatusCodes.Status409Conflict);
        }

        var previousQuantity = item.Quantity;
        var newQuantity = previousQuantity + request.Quantity;
        item.AverageCost = decimal.Round(
            (item.AverageCost * previousQuantity + request.UnitCost * request.Quantity) / newQuantity,
            4,
            MidpointRounding.AwayFromZero);
        item.Quantity = newQuantity;
        item.UpdatedAt = DateTime.UtcNow;
        _db.InventoryPurchases.Add(CreatePurchase(
            item,
            request.Quantity,
            request.UnitCost,
            request.PurchasedAt?.ToUniversalTime() ?? DateTime.UtcNow));
        await _db.SaveChangesAsync(cancellationToken);
        return OperationResult<InventoryDtos.InventoryItemResponse>.Success(ToResponse(item));
    }

    private static string? ValidateCreate(InventoryDtos.InventoryItemRequest request)
    {
        var detailsError = ValidateDetails(request.Name, request.Description, request.Price);
        if (detailsError is not null)
        {
            return detailsError;
        }
        if (request.Quantity is < 0 or > 1_000_000 ||
            request.Quantity > 0 && request.UnitCost is not (> 0 and <= 1_000_000) ||
            request.UnitCost is <= 0 or > 1_000_000)
        {
            return "Initial stock must be between 0 and 1,000,000 units; stock purchases require a unit cost greater than zero.";
        }

        return null;
    }

    private static string? ValidateDetails(string name, string? description, decimal price)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > 120)
        {
            return "Enter an inventory item name up to 120 characters.";
        }
        if (description?.Length > 500)
        {
            return "Description cannot exceed 500 characters.";
        }
        if (price is <= 0 or > 1_000_000)
        {
            return "The customer unit price must be greater than zero and no more than 1,000,000.";
        }

        return null;
    }

    private static InventoryPurchase CreatePurchase(
        InventoryItem item,
        int quantity,
        decimal unitCost,
        DateTime purchasedAt)
    {
        return new InventoryPurchase
        {
            InventoryItem = item,
            InventoryItemId = item.Id,
            ItemName = item.Name,
            Quantity = quantity,
            UnitCost = unitCost,
            TotalCost = unitCost * quantity,
            PurchasedAt = purchasedAt
        };
    }

    private static InventoryDtos.InventoryItemResponse ToResponse(InventoryItem item)
    {
        return new InventoryDtos.InventoryItemResponse(
            item.Id,
            item.Name,
            item.Description,
            item.Price,
            item.AverageCost,
            item.Quantity,
            item.IsActive,
            item.UpdatedAt);
    }

    private static OperationResult<T> Failure<T>(string message, int statusCode)
    {
        return OperationResult<T>.Failure(message, statusCode);
    }
}
