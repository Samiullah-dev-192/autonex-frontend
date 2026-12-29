using System.Text.Json;
using AutoNex.Api.Data;
using AutoNex.Api.Dtos;
using AutoNex.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace AutoNex.Api.Services;

public class FinanceService
{
    private static readonly string[] AcceptedStatuses =
    [
        RepairStatuses.Accepted,
        RepairStatuses.CheckedIn,
        RepairStatuses.InProgress,
        RepairStatuses.AwaitingApproval,
        RepairStatuses.ReadyForPickup,
        RepairStatuses.Completed
    ];

    private static readonly HashSet<string> ExpenseCategories = new(StringComparer.Ordinal)
    {
        "Mechanic salary",
        "Rent",
        "Utilities",
        "Maintenance",
        "Marketing",
        "Other"
    };

    private readonly AppDbContext _db;

    public FinanceService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<FinanceDtos.SummaryResponse> GetSummaryAsync(
        int year,
        int month,
        CancellationToken cancellationToken)
    {
        var start = new DateTime(year, month, 1, 0, 0, 0, DateTimeKind.Utc);
        var end = start.AddMonths(1);
        var jobs = await _db.RepairJobs
            .AsNoTracking()
            .Where(job => AcceptedStatuses.Contains(job.Status) &&
                ((job.AcceptedAt != null && job.AcceptedAt >= start && job.AcceptedAt < end) ||
                 (job.AcceptedAt == null && job.CreatedAt >= start && job.CreatedAt < end)))
            .Select(job => new
            {
                job.Id,
                job.Customer.Name,
                job.VehicleRegistration,
                job.Service,
                job.AcceptedAt,
                job.CreatedAt,
                job.Estimate,
                job.PartsCostJson
            })
            .ToListAsync(cancellationToken);

        var bookingRows = jobs.Select(job =>
        {
            var parts = JsonSerializer.Deserialize<List<RepairDtos.PartCostSnapshot>>(job.PartsCostJson) ?? [];
            var partsCost = parts.Sum(part => part.UnitCost * part.Quantity);
            return new FinanceDtos.AcceptedBookingResponse(
                job.Id,
                job.Name,
                job.VehicleRegistration,
                job.Service,
                job.AcceptedAt ?? job.CreatedAt,
                job.Estimate,
                partsCost,
                job.Estimate - partsCost);
        }).OrderByDescending(job => job.AcceptedAt).ToList();

        var expenses = await _db.OperatingExpenses
            .AsNoTracking()
            .Where(expense => expense.ExpenseDate >= start && expense.ExpenseDate < end)
            .OrderByDescending(expense => expense.ExpenseDate)
            .ToListAsync(cancellationToken);
        var purchases = await _db.InventoryPurchases
            .AsNoTracking()
            .Where(purchase => purchase.PurchasedAt >= start && purchase.PurchasedAt < end)
            .OrderByDescending(purchase => purchase.PurchasedAt)
            .ToListAsync(cancellationToken);

        var revenue = bookingRows.Sum(booking => booking.Estimate);
        var costOfGoodsSold = bookingRows.Sum(booking => booking.PartsCost);
        var operatingExpenses = expenses.Sum(expense => expense.Amount);
        var stockPurchases = purchases.Sum(purchase => purchase.TotalCost);
        var grossProfit = revenue - costOfGoodsSold;
        return new FinanceDtos.SummaryResponse(
            year,
            month,
            revenue,
            stockPurchases,
            costOfGoodsSold,
            operatingExpenses,
            grossProfit,
            grossProfit - operatingExpenses,
            bookingRows.Count,
            bookingRows.Take(50).ToList(),
            expenses.Take(50).Select(ToResponse).ToList(),
            purchases.Take(50).Select(ToResponse).ToList());
    }

    public async Task<OperationResult<FinanceDtos.ExpenseResponse>> CreateExpenseAsync(
        FinanceDtos.ExpenseRequest request,
        CancellationToken cancellationToken)
    {
        if (!ExpenseCategories.Contains(request.Category) ||
            string.IsNullOrWhiteSpace(request.Description) ||
            request.Description.Trim().Length > 200 ||
            request.Amount is <= 0 or > 10_000_000 ||
            request.ExpenseDate > DateTime.UtcNow.AddDays(1) ||
            request.Category == "Mechanic salary" && request.MechanicId is null)
        {
            return OperationResult<FinanceDtos.ExpenseResponse>.Failure(
                "Choose a valid expense category, description, amount, and payment date. Salary entries must select a mechanic.",
                StatusCodes.Status400BadRequest);
        }

        Mechanic? mechanic = null;
        if (request.MechanicId is not null)
        {
            mechanic = await _db.Mechanics.SingleOrDefaultAsync(
                candidate => candidate.Id == request.MechanicId,
                cancellationToken);
            if (mechanic is null)
            {
                return OperationResult<FinanceDtos.ExpenseResponse>.Failure(
                    "The selected mechanic was not found.",
                    StatusCodes.Status404NotFound);
            }
        }

        var expense = new OperatingExpense
        {
            Category = request.Category,
            Description = request.Description.Trim(),
            Amount = request.Amount,
            ExpenseDate = NormalizeUtc(request.ExpenseDate),
            MechanicId = mechanic?.Id,
            MechanicName = mechanic?.Name
        };
        _db.OperatingExpenses.Add(expense);
        await _db.SaveChangesAsync(cancellationToken);
        return OperationResult<FinanceDtos.ExpenseResponse>.Success(ToResponse(expense));
    }

    public async Task<OperationResult<bool>> DeleteExpenseAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        var expense = await _db.OperatingExpenses.SingleOrDefaultAsync(
            candidate => candidate.Id == id,
            cancellationToken);
        if (expense is null)
        {
            return OperationResult<bool>.Failure("Expense record was not found.", StatusCodes.Status404NotFound);
        }

        _db.OperatingExpenses.Remove(expense);
        await _db.SaveChangesAsync(cancellationToken);
        return OperationResult<bool>.Success(true);
    }

    private static DateTime NormalizeUtc(DateTime value)
    {
        return value.Kind == DateTimeKind.Utc
            ? value
            : DateTime.SpecifyKind(value, DateTimeKind.Utc);
    }

    private static FinanceDtos.ExpenseResponse ToResponse(OperatingExpense expense)
    {
        return new FinanceDtos.ExpenseResponse(
            expense.Id,
            expense.Category,
            expense.Description,
            expense.Amount,
            expense.ExpenseDate,
            expense.MechanicId,
            expense.MechanicName);
    }

    private static FinanceDtos.StockPurchaseResponse ToResponse(InventoryPurchase purchase)
    {
        return new FinanceDtos.StockPurchaseResponse(
            purchase.Id,
            purchase.ItemName,
            purchase.Quantity,
            purchase.UnitCost,
            purchase.TotalCost,
            purchase.PurchasedAt);
    }
}
