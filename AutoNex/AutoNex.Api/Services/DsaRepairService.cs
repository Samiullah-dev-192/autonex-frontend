using System.Text.Json;
using AutoNex.Api.Data;
using AutoNex.Api.DataStructures;
using AutoNex.Api.Dtos;
using AutoNex.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace AutoNex.Api.Services;

public class RepairService
{
    private const decimal PriorityFee = 1500m;
    private readonly AppDbContext _db;
    private readonly UndoService _undo;

    public RepairService(AppDbContext db, UndoService undo)
    {
        _db = db;
        _undo = undo;
    }

    public async Task<OperationResult<RepairDtos.RepairJobResponse>> CreateAsync(
        Guid customerId,
        RepairDtos.CreateRepairRequest request,
        CancellationToken cancellationToken)
    {
        var service = ResolveService(request);
        var validationError = ValidateCreateRequest(request, service);
        if (validationError is not null)
        {
            return OperationResult<RepairDtos.RepairJobResponse>.Failure(
                validationError,
                StatusCodes.Status400BadRequest);
        }

        var customer = await _db.Users.SingleOrDefaultAsync(
            user => user.Id == customerId && user.Role == "Customer",
            cancellationToken);
        if (customer is null)
        {
            return OperationResult<RepairDtos.RepairJobResponse>.Failure(
                "Customer account was not found.",
                StatusCodes.Status404NotFound);
        }

        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);
        if (await _db.RepairJobs.AnyAsync(
            candidate => candidate.ServiceDate == request.ServiceDate &&
                candidate.Status != RepairStatuses.Pending &&
                candidate.Status != RepairStatuses.Rejected &&
                candidate.Status != RepairStatuses.Completed,
            cancellationToken))
        {
            await transaction.RollbackAsync(cancellationToken);
            return OperationResult<RepairDtos.RepairJobResponse>.Failure(
                "That service time slot is no longer available. Please choose another time.",
                StatusCodes.Status409Conflict);
        }

        var reservedParts = new List<RepairDtos.RepairPartRequest>(request.Parts.Count);
        var costSnapshots = new List<RepairDtos.PartCostSnapshot>(request.Parts.Count);
        var requestedIds = request.Parts.Select(part => part.InventoryItemId).ToArray();
        var partIds = await _db.InventoryItems
            .AsNoTracking()
            .Where(item => requestedIds.Contains(item.Id) && item.IsActive)
            .Select(item => item.Id)
            .ToListAsync(cancellationToken);
        var sortedPartIds = MergeSort.Sort(partIds, Comparer<Guid>.Default);
        foreach (var selection in request.Parts)
        {
            var partIndex = BinarySearching.BinarySearch(
                sortedPartIds,
                selection.InventoryItemId,
                id => id,
                Comparer<Guid>.Default);
            if (partIndex < 0)
            {
                var unavailableItem = await _db.InventoryItems
                    .AsNoTracking()
                    .SingleOrDefaultAsync(item => item.Id == selection.InventoryItemId, cancellationToken);
                await transaction.RollbackAsync(cancellationToken);
                return OperationResult<RepairDtos.RepairJobResponse>.Failure(
                    unavailableItem is null || !unavailableItem.IsActive
                        ? "A selected part is no longer available. Refresh the parts list and try again."
                        : $"Only {unavailableItem.Quantity} {unavailableItem.Name} available. Reduce the quantity and try again.",
                    StatusCodes.Status409Conflict);
            }

            var now = DateTime.UtcNow;
            var reserved = await _db.InventoryItems
                .Where(item => item.Id == selection.InventoryItemId &&
                    item.IsActive && item.Quantity >= selection.Quantity)
                .ExecuteUpdateAsync(updates => updates
                    .SetProperty(item => item.Quantity, item => item.Quantity - selection.Quantity)
                    .SetProperty(item => item.UpdatedAt, now), cancellationToken);
            if (reserved == 0)
            {
                var availableItem = await _db.InventoryItems
                    .AsNoTracking()
                    .SingleOrDefaultAsync(item => item.Id == selection.InventoryItemId, cancellationToken);
                await transaction.RollbackAsync(cancellationToken);
                var message = availableItem is null || !availableItem.IsActive
                    ? "A selected part is no longer available. Refresh the parts list and try again."
                    : $"Only {availableItem.Quantity} {availableItem.Name} available. Reduce the quantity and try again.";
                return OperationResult<RepairDtos.RepairJobResponse>.Failure(
                    message,
                    StatusCodes.Status409Conflict);
            }

            var item = await _db.InventoryItems
                .AsNoTracking()
                .SingleAsync(candidate => candidate.Id == selection.InventoryItemId, cancellationToken);
            reservedParts.Add(new RepairDtos.RepairPartRequest(
                item.Id,
                item.Name,
                item.Price,
                selection.Quantity));
            costSnapshots.Add(new RepairDtos.PartCostSnapshot(
                item.Name,
                selection.Quantity,
                item.AverageCost));
        }

        var estimate = service!.BasePrice +
            (request.IsPriority ? PriorityFee : 0m) +
            reservedParts.Sum(part => part.Price * part.Quantity);
        if (estimate > 10_000_000m)
        {
            await transaction.RollbackAsync(cancellationToken);
            return OperationResult<RepairDtos.RepairJobResponse>.Failure(
                "The booking total exceeds the supported limit.",
                StatusCodes.Status400BadRequest);
        }

        var job = new RepairJob
        {
            CustomerId = customerId,
            VehicleMake = request.VehicleMake.Trim(),
            VehicleModel = request.VehicleModel.Trim(),
            VehicleYear = request.VehicleYear.Trim(),
            VehicleRegistration = request.VehicleRegistration.Trim().ToUpperInvariant(),
            Service = service.Name,
            ServiceDate = request.ServiceDate,
            IsPriority = request.IsPriority,
            Estimate = estimate,
            FinalCost = estimate,
            PartsJson = JsonSerializer.Serialize(reservedParts),
            PartsCostJson = JsonSerializer.Serialize(costSnapshots),
            Status = RepairStatuses.Pending
        };
        job.History.Add(new RepairHistory { Message = "Booking submitted; awaiting workshop review." });
        _db.RepairJobs.Add(job);
        await _db.SaveChangesAsync(cancellationToken);
        await _db.Entry(job).Reference(candidate => candidate.Customer).LoadAsync(cancellationToken);
        await _db.Entry(job).Collection(candidate => candidate.History).LoadAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return OperationResult<RepairDtos.RepairJobResponse>.Success(ToResponse(job));
    }

    public async Task<IReadOnlyList<RepairDtos.RepairJobResponse>> GetCustomerJobsAsync(
        Guid customerId,
        CancellationToken cancellationToken)
    {
        var jobs = await DetailQuery()
            .Where(job => job.CustomerId == customerId)
            .OrderByDescending(job => job.CreatedAt)
            .ToListAsync(cancellationToken);
        return jobs.Select(ToResponse).ToList();
    }

    public async Task<IReadOnlyList<DateTime>> GetUnavailableSlotsAsync(CancellationToken cancellationToken)
    {
        var serviceDates = await _db.RepairJobs
            .AsNoTracking()
            .Where(job => job.ServiceDate >= DateTime.UtcNow.AddDays(-1) &&
                job.Status != RepairStatuses.Pending &&
                job.Status != RepairStatuses.Rejected &&
                job.Status != RepairStatuses.Completed)
            .Select(job => job.ServiceDate)
            .Distinct()
            .ToListAsync(cancellationToken);
        return serviceDates
            .Select(serviceDate => DateTime.SpecifyKind(serviceDate, DateTimeKind.Utc))
            .ToList();
    }

    public async Task<OperationResult<RepairDtos.RepairJobResponse>> GetCustomerJobAsync(
        Guid customerId,
        Guid repairId,
        CancellationToken cancellationToken)
    {
        var job = await DetailQuery().SingleOrDefaultAsync(
            candidate => candidate.Id == repairId && candidate.CustomerId == customerId,
            cancellationToken);
        return job is null
            ? OperationResult<RepairDtos.RepairJobResponse>.Failure(
                "Repair booking was not found.",
                StatusCodes.Status404NotFound)
            : OperationResult<RepairDtos.RepairJobResponse>.Success(ToResponse(job));
    }

    public async Task<IReadOnlyList<RepairDtos.RepairJobResponse>> GetAdminQueueAsync(
        CancellationToken cancellationToken)
    {
        var pendingJobs = await DetailQuery()
            .AsNoTracking()
            .Where(job => job.Status == RepairStatuses.Pending)
            .ToListAsync(cancellationToken);
        var orderedJobs = DictionaryRepairService.BuildPendingSchedule(pendingJobs);
        return orderedJobs.Select(ToResponse).ToList();
    }

    public async Task<IReadOnlyList<RepairDtos.RepairJobResponse>> GetAdminJobsAsync(
        string? search,
        string sortBy,
        CancellationToken cancellationToken)
    {
        var jobs = await DetailQuery()
            .AsNoTracking()
            .ToListAsync(cancellationToken);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            jobs = LinearSearching.LinearSearchAll(jobs, job =>
                string.Join(' ', job.Customer.Name, job.Customer.Email, job.VehicleMake, job.VehicleModel,
                        job.VehicleYear, job.VehicleRegistration, job.Service, job.Status)
                    .Contains(term, StringComparison.OrdinalIgnoreCase));
        }

        List<RepairJob> orderedJobs;
        if (sortBy == "time")
        {
            orderedJobs = BubbleSort.Sort(jobs, Comparer<RepairJob>.Create((left, right) =>
            {
                var dateOrder = left.ServiceDate.CompareTo(right.ServiceDate);
                return dateOrder != 0 ? dateOrder : left.CreatedAt.CompareTo(right.CreatedAt);
            }));
        }
        else if (sortBy == "estimate")
        {
            orderedJobs = MergeSort.Sort(jobs, Comparer<RepairJob>.Create((left, right) =>
            {
                var estimateOrder = right.Estimate.CompareTo(left.Estimate);
                return estimateOrder != 0 ? estimateOrder : right.CreatedAt.CompareTo(left.CreatedAt);
            }));
        }
        else
        {
            var pendingJobs = jobs.Where(job => job.Status == RepairStatuses.Pending).ToList();
            var scheduledPendingJobs = DictionaryRepairService.BuildPendingSchedule(pendingJobs);
            orderedJobs = scheduledPendingJobs
                .Concat(jobs.Where(job => job.Status != RepairStatuses.Pending)
                    .OrderByDescending(job => job.UpdatedAt)
                    .ThenByDescending(job => job.CreatedAt))
                .ToList();
        }

        return orderedJobs.Select(ToResponse).ToList();
    }

    public async Task<OperationResult<RepairDtos.RepairJobResponse>> DecideBookingAsync(
        Guid repairId,
        RepairDtos.RepairDecisionRequest request,
        CancellationToken cancellationToken)
    {
        if (request.Note?.Length > 300)
        {
            return BadRequest("Decision note cannot exceed 300 characters.");
        }

        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);
        var job = await GetTrackedJobAsync(repairId, cancellationToken);
        if (job is null)
        {
            return NotFound();
        }

        if (job.Status != RepairStatuses.Pending)
        {
            return Conflict("Only pending bookings can be accepted or rejected.");
        }

        if (request.Accept && await _db.RepairJobs.AnyAsync(
            candidate => candidate.Id != job.Id &&
                candidate.ServiceDate == job.ServiceDate &&
                candidate.Status != RepairStatuses.Pending &&
                candidate.Status != RepairStatuses.Rejected &&
                candidate.Status != RepairStatuses.Completed,
            cancellationToken))
        {
            return Conflict("Another booking has already been accepted for this service time slot.");
        }

        if (!request.Accept)
        {
            var reservedParts = JsonSerializer.Deserialize<List<RepairDtos.RepairPartRequest>>(job.PartsJson) ?? [];
            foreach (var part in reservedParts.Where(part => part.InventoryItemId is not null))
            {
                var now = DateTime.UtcNow;
                var restored = await _db.InventoryItems
                    .Where(item => item.Id == part.InventoryItemId)
                    .ExecuteUpdateAsync(updates => updates
                        .SetProperty(item => item.Quantity, item => item.Quantity + part.Quantity)
                        .SetProperty(item => item.UpdatedAt, now), cancellationToken);
                if (restored == 0)
                {
                    await transaction.RollbackAsync(cancellationToken);
                    return OperationResult<RepairDtos.RepairJobResponse>.Failure(
                        $"Could not restore reserved stock for {part.Name}.",
                        StatusCodes.Status409Conflict);
                }
            }
        }

        job.Status = request.Accept ? RepairStatuses.Accepted : RepairStatuses.Rejected;
        if (request.Accept)
        {
            job.AcceptedAt = DateTime.UtcNow;
        }
        AddHistory(job, request.Accept
            ? "Workshop accepted the service booking."
            : $"Workshop rejected the service booking.{FormatNote(request.Note)}");
        await SaveAndLoadAsync(job, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return OperationResult<RepairDtos.RepairJobResponse>.Success(ToResponse(job));
    }

    public async Task<OperationResult<RepairDtos.RepairJobResponse>> AssignMechanicAsync(
        Guid repairId,
        Guid mechanicId,
        CancellationToken cancellationToken)
    {
        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);
        var job = await GetTrackedJobAsync(repairId, cancellationToken);
        if (job is null)
        {
            return NotFound();
        }

        if (job.Status is RepairStatuses.Pending or RepairStatuses.Rejected or RepairStatuses.Completed)
        {
            return Conflict("A mechanic can be assigned only after the booking is accepted and before completion.");
        }

        var mechanic = await _db.Mechanics.SingleOrDefaultAsync(
            candidate => candidate.Id == mechanicId && candidate.IsActive,
            cancellationToken);
        if (mechanic is null)
        {
            return OperationResult<RepairDtos.RepairJobResponse>.Failure(
                "Active mechanic was not found.",
                StatusCodes.Status404NotFound);
        }

        var slotIsOccupied = await _db.RepairJobs.AnyAsync(
            candidate => candidate.Id != job.Id &&
                candidate.ServiceDate == job.ServiceDate &&
                candidate.Status != RepairStatuses.Pending &&
                candidate.Status != RepairStatuses.Rejected &&
                candidate.Status != RepairStatuses.Completed,
            cancellationToken);
        if (slotIsOccupied)
        {
            return Conflict("Another booking already occupies this service time slot.");
        }

        var previousMechanicId = job.MechanicId;
        job.MechanicId = mechanic.Id;
        if (previousMechanicId != mechanic.Id)
        {
            _undo.RecordMechanicAssignment(
                job.Id,
                previousMechanicId,
                mechanic.Id,
                $"Assigned {mechanic.Name} to {job.VehicleRegistration}.");
        }

        AddHistory(job, $"Mechanic assigned: {mechanic.Name}.");
        await SaveAndLoadAsync(job, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return OperationResult<RepairDtos.RepairJobResponse>.Success(ToResponse(job));
    }

    public async Task<IReadOnlyList<RepairDtos.MechanicResponse>> GetMechanicsAsync(
        CancellationToken cancellationToken)
    {
        var mechanics = await _db.Mechanics
            .AsNoTracking()
            .Where(mechanic => mechanic.IsActive)
            .ToListAsync(cancellationToken);
        return InsertionSort.Sort(mechanics, Comparer<Mechanic>.Create((left, right) =>
                StringComparer.OrdinalIgnoreCase.Compare(left.Name, right.Name)))
            .Select(mechanic => new RepairDtos.MechanicResponse(
                mechanic.Id,
                mechanic.Name,
                mechanic.Specialty,
                mechanic.IsActive))
            .ToList();
    }

    public async Task<OperationResult<RepairDtos.MechanicResponse>> CreateMechanicAsync(
        RepairDtos.CreateMechanicRequest request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Name) || string.IsNullOrWhiteSpace(request.Specialty))
        {
            return OperationResult<RepairDtos.MechanicResponse>.Failure(
                "Mechanic name and specialty are required.",
                StatusCodes.Status400BadRequest);
        }

        var name = request.Name.Trim();
        var specialty = request.Specialty.Trim();
        if (name.Length is < 2 or > 100 || specialty.Length is < 2 or > 100)
        {
            return OperationResult<RepairDtos.MechanicResponse>.Failure(
                "Mechanic name and specialty must contain 2–100 characters.",
                StatusCodes.Status400BadRequest);
        }

        var mechanic = new Mechanic { Name = name, Specialty = specialty };
        _db.Mechanics.Add(mechanic);
        await _db.SaveChangesAsync(cancellationToken);
        return OperationResult<RepairDtos.MechanicResponse>.Success(
            new RepairDtos.MechanicResponse(mechanic.Id, mechanic.Name, mechanic.Specialty, mechanic.IsActive));
    }

    public async Task<OperationResult<RepairDtos.RepairJobResponse>> UpdateProgressAsync(
        Guid repairId,
        RepairDtos.RepairProgressRequest request,
        CancellationToken cancellationToken)
    {
        var job = await GetTrackedJobAsync(repairId, cancellationToken);
        if (job is null)
        {
            return NotFound();
        }

        var allowedStatuses = new[]
        {
            RepairStatuses.CheckedIn,
            RepairStatuses.InProgress,
            RepairStatuses.ReadyForPickup,
            RepairStatuses.Completed
        };
        if (!allowedStatuses.Contains(request.Status, StringComparer.Ordinal))
        {
            return BadRequest("Choose a supported repair status.");
        }

        if (job.Status is RepairStatuses.Pending or RepairStatuses.Rejected or RepairStatuses.AwaitingApproval)
        {
            return Conflict("Accept the booking and resolve any pending approval before changing repair progress.");
        }

        if (request.ProgressStage is < 1 or > 9 || string.IsNullOrWhiteSpace(request.Update) ||
            request.Update.Trim().Length > 300)
        {
            return BadRequest("Progress stage must be 1–9 and the update must contain 1–300 characters.");
        }

        if (request.Status == RepairStatuses.Completed && job.ApprovalStatus == "Pending")
        {
            return Conflict("Complete the repair only after the customer responds to additional work.");
        }

        job.Status = request.Status;
        job.ProgressStage = request.Status == RepairStatuses.Completed ? job.TotalStages : request.ProgressStage;
        job.EstimatedCompletion = request.EstimatedCompletion;
        job.FinalCost = job.Estimate + (job.ApprovalStatus == "Approved" ? job.ExtraWorkAmount ?? 0 : 0);
        AddHistory(job, request.Update.Trim());
        await SaveAndLoadAsync(job, cancellationToken);
        return OperationResult<RepairDtos.RepairJobResponse>.Success(ToResponse(job));
    }

    public async Task<OperationResult<RepairDtos.RepairJobResponse>> RequestExtraWorkAsync(
        Guid repairId,
        RepairDtos.ExtraWorkRequest request,
        CancellationToken cancellationToken)
    {
        var job = await GetTrackedJobAsync(repairId, cancellationToken);
        if (job is null)
        {
            return NotFound();
        }

        if (job.Status != RepairStatuses.InProgress || job.ApprovalStatus == "Pending")
        {
            return Conflict("Additional work can be requested while a repair is in progress and no request is pending.");
        }

        if (string.IsNullOrWhiteSpace(request.Description) || request.Description.Trim().Length > 160 ||
            request.Amount <= 0 || request.Amount > 1_000_000 ||
            string.IsNullOrWhiteSpace(request.Note) || request.Note.Trim().Length > 500)
        {
            return BadRequest("Provide a description, a positive extra cost, and a reason (maximum 500 characters).");
        }

        job.ExtraWorkDescription = request.Description.Trim();
        job.ExtraWorkAmount = request.Amount;
        job.ExtraWorkNote = request.Note.Trim();
        job.ApprovalStatus = "Pending";
        job.Status = RepairStatuses.AwaitingApproval;
        AddHistory(job, $"Customer approval requested for {job.ExtraWorkDescription}.");
        await SaveAndLoadAsync(job, cancellationToken);
        return OperationResult<RepairDtos.RepairJobResponse>.Success(ToResponse(job));
    }

    public async Task<OperationResult<RepairDtos.RepairJobResponse>> DecideExtraWorkAsync(
        Guid customerId,
        Guid repairId,
        RepairDtos.ApprovalDecisionRequest request,
        CancellationToken cancellationToken)
    {
        var job = await _db.RepairJobs.SingleOrDefaultAsync(
            candidate => candidate.Id == repairId && candidate.CustomerId == customerId,
            cancellationToken);
        if (job is null)
        {
            return NotFound();
        }

        if (job.Status != RepairStatuses.AwaitingApproval || job.ApprovalStatus != "Pending")
        {
            return Conflict("There is no pending additional-work request for this repair.");
        }

        job.ApprovalStatus = request.Approve ? "Approved" : "Rejected";
        job.Status = RepairStatuses.InProgress;
        job.FinalCost = job.Estimate + (request.Approve ? job.ExtraWorkAmount ?? 0 : 0);
        AddHistory(job, request.Approve
            ? "Customer approved the additional work."
            : "Customer declined the additional work.");
        await SaveAndLoadAsync(job, cancellationToken);
        return OperationResult<RepairDtos.RepairJobResponse>.Success(ToResponse(job));
    }

    private IQueryable<RepairJob> DetailQuery()
    {
        return _db.RepairJobs
            .Include(job => job.Customer)
            .Include(job => job.Mechanic)
            .Include(job => job.History);
    }

    private async Task<RepairJob?> GetTrackedJobAsync(Guid repairId, CancellationToken cancellationToken)
    {
        return await DetailQuery().SingleOrDefaultAsync(job => job.Id == repairId, cancellationToken);
    }

    private async Task SaveAndLoadAsync(RepairJob job, CancellationToken cancellationToken)
    {
        job.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(cancellationToken);
        await _db.Entry(job).Reference(candidate => candidate.Customer).LoadAsync(cancellationToken);
        await _db.Entry(job).Reference(candidate => candidate.Mechanic).LoadAsync(cancellationToken);
        await _db.Entry(job).Collection(candidate => candidate.History).LoadAsync(cancellationToken);
    }

    private void AddHistory(RepairJob job, string message)
    {
        _db.RepairHistories.Add(new RepairHistory { RepairJobId = job.Id, Message = message });
    }

    private static RepairDtos.RepairJobResponse ToResponse(RepairJob job)
    {
        var parts = JsonSerializer.Deserialize<List<RepairDtos.RepairPartRequest>>(job.PartsJson) ?? [];
        var timeline = new SinglyLinkedList<RepairDtos.HistoryItemDto>();
        foreach (var item in job.History.OrderBy(item => item.CreatedAt).ThenBy(item => item.Id))
        {
            timeline.AddLast(new RepairDtos.HistoryItemDto(item.Message, item.CreatedAt));
        }

        return new RepairDtos.RepairJobResponse(
            job.Id,
            job.CustomerId,
            job.Customer.Name,
            job.Customer.Email,
            job.VehicleMake,
            job.VehicleModel,
            job.VehicleYear,
            job.VehicleRegistration,
            job.Service,
            job.ServiceDate,
            job.IsPriority,
            job.Estimate,
            job.FinalCost,
            parts,
            job.Status,
            job.MechanicId,
            job.Mechanic?.Name,
            job.ProgressStage,
            job.TotalStages,
            job.EstimatedCompletion,
            job.ExtraWorkDescription,
            job.ExtraWorkAmount,
            job.ExtraWorkNote,
            job.ApprovalStatus,
            timeline.ToList());
    }

    private static string? ValidateCreateRequest(RepairDtos.CreateRepairRequest request, ServiceItem? service)
    {
        if (string.IsNullOrWhiteSpace(request.VehicleMake) || request.VehicleMake.Trim().Length > 80 ||
            string.IsNullOrWhiteSpace(request.VehicleModel) || request.VehicleModel.Trim().Length > 80 ||
            string.IsNullOrWhiteSpace(request.VehicleYear) || request.VehicleYear.Trim().Length > 10 ||
            string.IsNullOrWhiteSpace(request.VehicleRegistration) || request.VehicleRegistration.Trim().Length > 20 ||
            string.IsNullOrWhiteSpace(request.Service) || request.Service.Trim().Length > 120)
        {
            return "Vehicle details and service are required and must fit the supported lengths.";
        }

        if (service is null)
        {
            return "Choose a service from the available service catalog.";
        }

        if (request.ServiceDate < DateTime.UtcNow.AddDays(-1) || request.ServiceDate > DateTime.UtcNow.AddYears(1))
        {
            return "Choose a service date within the next year.";
        }

        if (request.Parts is null || request.Parts.Count > 30 ||
            request.Parts.Any(part => part is null || part.InventoryItemId == Guid.Empty ||
                part.Quantity is < 1 or > 1000) ||
            request.Parts.Select(part => part.InventoryItemId).Distinct().Count() != request.Parts.Count)
        {
            return "Select up to 30 unique inventory items with quantities between 1 and 1,000.";
        }

        return null;
    }

    private static ServiceItem? ResolveService(RepairDtos.CreateRepairRequest request)
    {
        return string.IsNullOrWhiteSpace(request.ServiceId)
            ? ServiceCatalog.FindByName(request.Service ?? "")
            : ServiceCatalog.FindById(request.ServiceId);
    }

    private static OperationResult<RepairDtos.RepairJobResponse> NotFound()
    {
        return OperationResult<RepairDtos.RepairJobResponse>.Failure(
            "Repair booking was not found.",
            StatusCodes.Status404NotFound);
    }

    private static OperationResult<RepairDtos.RepairJobResponse> Conflict(string error)
    {
        return OperationResult<RepairDtos.RepairJobResponse>.Failure(error, StatusCodes.Status409Conflict);
    }

    private static OperationResult<RepairDtos.RepairJobResponse> BadRequest(string error)
    {
        return OperationResult<RepairDtos.RepairJobResponse>.Failure(error, StatusCodes.Status400BadRequest);
    }

    private static string FormatNote(string? note)
    {
        return string.IsNullOrWhiteSpace(note) ? "" : $" Note: {note.Trim()}";
    }
}
