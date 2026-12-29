namespace AutoNex.Api.Dtos;

public class RepairDtos
{
    public sealed record InventoryPartSelection(Guid InventoryItemId, int Quantity);
    public sealed record PartCostSnapshot(string Name, int Quantity, decimal UnitCost);
    public sealed record RepairPartRequest(
        Guid? InventoryItemId,
        string Name,
        decimal Price,
        int Quantity = 1);
    public sealed record CreateRepairRequest(
        string VehicleMake,
        string VehicleModel,
        string VehicleYear,
        string VehicleRegistration,
        string Service,
        DateTime ServiceDate,
        bool IsPriority,
        List<InventoryPartSelection> Parts,
        string? ServiceId = null);
    public sealed record RepairDecisionRequest(bool Accept, string? Note);
    public sealed record AssignMechanicRequest(Guid MechanicId);
    public sealed record RepairProgressRequest(
        string Status,
        int ProgressStage,
        DateTime? EstimatedCompletion,
        string Update);
    public sealed record ExtraWorkRequest(string Description, decimal Amount, string Note);
    public sealed record ApprovalDecisionRequest(bool Approve);
    public sealed record CreateMechanicRequest(string Name, string Specialty);
    public sealed record HistoryItemDto(string Message, DateTime CreatedAt);
    public sealed record RepairJobResponse(
        Guid Id,
        Guid CustomerId,
        string CustomerName,
        string CustomerEmail,
        string VehicleMake,
        string VehicleModel,
        string VehicleYear,
        string VehicleRegistration,
        string Service,
        DateTime ServiceDate,
        bool IsPriority,
        decimal Estimate,
        decimal FinalCost,
        IReadOnlyList<RepairPartRequest> Parts,
        string Status,
        Guid? MechanicId,
        string? MechanicName,
        int ProgressStage,
        int TotalStages,
        DateTime? EstimatedCompletion,
        string? ExtraWorkDescription,
        decimal? ExtraWorkAmount,
        string? ExtraWorkNote,
        string? ApprovalStatus,
        IReadOnlyList<HistoryItemDto> History);
    public sealed record MechanicResponse(Guid Id, string Name, string Specialty, bool IsActive);
}
