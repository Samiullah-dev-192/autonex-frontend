namespace AutoNex.Api.Dtos;

public static class FinanceDtos
{
    public sealed record ExpenseRequest(
        string Category,
        string Description,
        decimal Amount,
        DateTime ExpenseDate,
        Guid? MechanicId);

    public sealed record ExpenseResponse(
        Guid Id,
        string Category,
        string Description,
        decimal Amount,
        DateTime ExpenseDate,
        Guid? MechanicId,
        string? MechanicName);

    public sealed record StockPurchaseResponse(
        Guid Id,
        string ItemName,
        int Quantity,
        decimal UnitCost,
        decimal TotalCost,
        DateTime PurchasedAt);

    public sealed record AcceptedBookingResponse(
        Guid Id,
        string CustomerName,
        string VehicleRegistration,
        string Service,
        DateTime AcceptedAt,
        decimal Estimate,
        decimal PartsCost,
        decimal GrossProfit);

    public sealed record SummaryResponse(
        int Year,
        int Month,
        decimal BookingRevenue,
        decimal StockPurchases,
        decimal CostOfGoodsSold,
        decimal OperatingExpenses,
        decimal GrossProfit,
        decimal NetProfit,
        int AcceptedBookingCount,
        IReadOnlyList<AcceptedBookingResponse> AcceptedBookings,
        IReadOnlyList<ExpenseResponse> Expenses,
        IReadOnlyList<StockPurchaseResponse> Purchases);
}
