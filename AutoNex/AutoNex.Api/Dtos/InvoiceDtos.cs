namespace AutoNex.Api.Dtos;

public class InvoiceDtos
{
    public sealed record InvoiceResponse(
        Guid RepairId,
        string InvoiceNumber,
        string CustomerName,
        string CustomerEmail,
        string VehicleMake,
        string VehicleModel,
        string VehicleYear,
        string VehicleRegistration,
        string Service,
        DateTime ServiceDate,
        bool IsPriority,
        decimal Amount,
        bool IsPaid,
        string BookingStatus,
        IReadOnlyList<RepairDtos.RepairPartRequest> Parts,
        string? ExtraWorkDescription,
        decimal? ExtraWorkAmount,
        string? ApprovalStatus);
}
