using System.Text.Json;
using AutoNex.Api.Data;
using AutoNex.Api.DataStructures;
using AutoNex.Api.Dtos;
using AutoNex.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace AutoNex.Api.Services;

public sealed class UndoService(AppDbContext db)
{
    private const string MechanicAssignment = "mechanic-assignment";
    private const string InventoryMetadata = "inventory-metadata";

    internal sealed record MechanicAssignmentSnapshot(Guid? MechanicId);
    internal sealed record InventoryMetadataSnapshot(string Name, string Description, decimal Price, bool IsActive);

    public void RecordMechanicAssignment(
        Guid repairId,
        Guid? beforeMechanicId,
        Guid? afterMechanicId,
        string description)
    {
        Record(
            MechanicAssignment,
            repairId,
            description,
            new MechanicAssignmentSnapshot(beforeMechanicId),
            new MechanicAssignmentSnapshot(afterMechanicId));
    }

    internal void RecordInventoryMetadata(
        Guid inventoryItemId,
        InventoryMetadataSnapshot before,
        InventoryMetadataSnapshot after,
        string description)
    {
        Record(InventoryMetadata, inventoryItemId, description, before, after);
    }

    public async Task<UndoDtos.UndoStateResponse> GetStateAsync(CancellationToken cancellationToken)
    {
        var stack = await BuildStackAsync(cancellationToken);
        return stack.IsEmpty
            ? new UndoDtos.UndoStateResponse(false, null, null)
            : new UndoDtos.UndoStateResponse(true, stack.Peek().Description, stack.Peek().CreatedAt);
    }

    public async Task<OperationResult<UndoDtos.UndoActionResponse>> UndoLatestAsync(
        CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var stack = await BuildStackAsync(cancellationToken);
        if (stack.IsEmpty)
        {
            return OperationResult<UndoDtos.UndoActionResponse>.Failure(
                "There are no reversible admin actions to undo.",
                StatusCodes.Status409Conflict);
        }

        var action = stack.Pop();
        var applied = action.ActionType switch
        {
            MechanicAssignment => await UndoMechanicAssignmentAsync(action, cancellationToken),
            InventoryMetadata => await UndoInventoryMetadataAsync(action, cancellationToken),
            _ => throw new InvalidOperationException($"Unsupported undo action type '{action.ActionType}'.")
        };
        if (applied is not null)
        {
            await transaction.RollbackAsync(cancellationToken);
            return OperationResult<UndoDtos.UndoActionResponse>.Failure(
                applied,
                StatusCodes.Status409Conflict);
        }

        action.IsUndone = true;
        action.UndoneAt = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return OperationResult<UndoDtos.UndoActionResponse>.Success(
            new UndoDtos.UndoActionResponse($"Undid: {action.Description}", action.CreatedAt));
    }

    private void Record<TSnapshot>(
        string actionType,
        Guid entityId,
        string description,
        TSnapshot before,
        TSnapshot after)
    {
        db.AdminUndoActions.Add(new AdminUndoAction
        {
            ActionType = actionType,
            EntityId = entityId,
            Description = description,
            BeforeJson = JsonSerializer.Serialize(before),
            AfterJson = JsonSerializer.Serialize(after)
        });
    }

    private async Task<CustomStack<AdminUndoAction>> BuildStackAsync(CancellationToken cancellationToken)
    {
        var actions = await db.AdminUndoActions
            .Where(action => !action.IsUndone)
            .OrderBy(action => action.CreatedAt)
            .ThenBy(action => action.Id)
            .ToListAsync(cancellationToken);
        var stack = new CustomStack<AdminUndoAction>();
        foreach (var action in actions)
        {
            stack.Push(action);
        }

        return stack;
    }

    private async Task<string?> UndoMechanicAssignmentAsync(
        AdminUndoAction action,
        CancellationToken cancellationToken)
    {
        var before = JsonSerializer.Deserialize<MechanicAssignmentSnapshot>(action.BeforeJson)
            ?? throw new InvalidOperationException("The saved mechanic undo snapshot is invalid.");
        var after = JsonSerializer.Deserialize<MechanicAssignmentSnapshot>(action.AfterJson)
            ?? throw new InvalidOperationException("The saved mechanic undo snapshot is invalid.");
        var job = await db.RepairJobs
            .Include(candidate => candidate.History)
            .SingleOrDefaultAsync(candidate => candidate.Id == action.EntityId, cancellationToken);
        if (job is null)
        {
            return "The repair no longer exists, so its mechanic assignment cannot be restored.";
        }

        if (job.MechanicId != after.MechanicId)
        {
            return "The mechanic assignment changed after this action; undo the newer change first.";
        }

        job.MechanicId = before.MechanicId;
        job.UpdatedAt = DateTime.UtcNow;
        db.RepairHistories.Add(new RepairHistory
        {
            RepairJobId = job.Id,
            Message = before.MechanicId is null
                ? "Admin undo: mechanic assignment removed."
                : "Admin undo: previous mechanic assignment restored."
        });
        return null;
    }

    private async Task<string?> UndoInventoryMetadataAsync(
        AdminUndoAction action,
        CancellationToken cancellationToken)
    {
        var before = JsonSerializer.Deserialize<InventoryMetadataSnapshot>(action.BeforeJson)
            ?? throw new InvalidOperationException("The saved inventory undo snapshot is invalid.");
        var after = JsonSerializer.Deserialize<InventoryMetadataSnapshot>(action.AfterJson)
            ?? throw new InvalidOperationException("The saved inventory undo snapshot is invalid.");
        var item = await db.InventoryItems.SingleOrDefaultAsync(
            candidate => candidate.Id == action.EntityId,
            cancellationToken);
        if (item is null)
        {
            return "The inventory item no longer exists, so its details cannot be restored.";
        }

        var current = new InventoryMetadataSnapshot(item.Name, item.Description, item.Price, item.IsActive);
        if (current != after)
        {
            return "The inventory details changed after this action; undo the newer change first.";
        }

        var nameAlreadyUsed = await db.InventoryItems.AnyAsync(
            candidate => candidate.Id != item.Id && candidate.Name == before.Name,
            cancellationToken);
        if (nameAlreadyUsed)
        {
            return "The previous item name is now in use, so the inventory edit cannot be restored.";
        }

        item.Name = before.Name;
        item.Description = before.Description;
        item.Price = before.Price;
        item.IsActive = before.IsActive;
        item.UpdatedAt = DateTime.UtcNow;
        return null;
    }
}
