using AutoNex.Api.Data;
using AutoNex.Api.Dtos;
using AutoNex.Api.Models;
using AutoNex.Api.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace AutoNex.Tests;

public class WorkflowIntegrationTests
{
    [Fact]
    public async Task GetUnavailableSlotsAsync_ReturnsActiveAcceptedSlotsButNotPendingSlots()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var db = database.Context;
        var customer = new User { Name = "Test Customer", Email = "customer@example.test" };
        var occupiedSlot = DateTime.UtcNow.AddDays(20);
        var acceptedBooking = CreateAcceptedBooking(customer, occupiedSlot);
        var pendingBooking = CreatePendingBooking(customer, occupiedSlot.AddHours(1), isPriority: false);
        db.AddRange(customer, acceptedBooking, pendingBooking);
        await db.SaveChangesAsync();

        var repairs = new RepairService(db, new UndoService(db));

        var unavailableSlots = await repairs.GetUnavailableSlotsAsync(CancellationToken.None);

        Assert.Equal([occupiedSlot], unavailableSlots);
        Assert.All(unavailableSlots, slot => Assert.Equal(DateTimeKind.Utc, slot.Kind));
    }

    [Fact]
    public async Task CreateAsync_RejectsBookingWhenItsSlotHasAlreadyBeenAccepted()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var db = database.Context;
        var customer = new User { Name = "Test Customer", Email = "customer@example.test" };
        var occupiedSlot = DateTime.UtcNow.AddDays(20);
        var acceptedBooking = CreateAcceptedBooking(customer, occupiedSlot);
        db.AddRange(customer, acceptedBooking);
        await db.SaveChangesAsync();

        var request = new RepairDtos.CreateRepairRequest(
            "Toyota",
            "Corolla",
            "2024",
            "TEST123",
            "General service",
            occupiedSlot,
            IsPriority: true,
            Parts: [],
            ServiceId: "general-service");
        var repairs = new RepairService(db, new UndoService(db));

        var result = await repairs.CreateAsync(customer.Id, request, CancellationToken.None);

        Assert.Equal(409, result.StatusCode);
        Assert.Contains("no longer available", result.Error);
        Assert.Equal(1, await db.RepairJobs.CountAsync());
    }

    [Fact]
    public async Task DecideBookingAsync_RejectsSecondBookingForAnAlreadyAcceptedTimeSlot()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var db = database.Context;
        var customer = new User { Name = "Test Customer", Email = "customer@example.test" };
        var slot = new DateTime(2026, 1, 15, 9, 0, 0, DateTimeKind.Utc);
        var priorityBooking = CreatePendingBooking(customer, slot, isPriority: true);
        var normalBooking = CreatePendingBooking(customer, slot, isPriority: false);
        db.AddRange(customer, priorityBooking, normalBooking);
        await db.SaveChangesAsync();

        var repairs = new RepairService(db, new UndoService(db));
        var firstResult = await repairs.DecideBookingAsync(
            priorityBooking.Id,
            new RepairDtos.RepairDecisionRequest(Accept: true, Note: null),
            CancellationToken.None);
        var secondResult = await repairs.DecideBookingAsync(
            normalBooking.Id,
            new RepairDtos.RepairDecisionRequest(Accept: true, Note: null),
            CancellationToken.None);

        Assert.NotNull(firstResult.Value);
        Assert.Equal(RepairStatuses.Accepted, priorityBooking.Status);
        Assert.Equal(409, secondResult.StatusCode);
        Assert.Contains("already been accepted", secondResult.Error);
        Assert.Equal(RepairStatuses.Pending, normalBooking.Status);
    }

    [Fact]
    public async Task AssignMechanicAsync_RejectsSecondBookingForSameMechanicAndTimeSlot()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var db = database.Context;
        var customer = new User { Name = "Test Customer", Email = "customer@example.test" };
        var mechanic = new Mechanic { Name = "Test Mechanic", Specialty = "General" };
        var slot = new DateTime(2026, 1, 15, 9, 0, 0, DateTimeKind.Utc);
        var firstBooking = CreateAcceptedBooking(customer, slot);
        var secondBooking = CreateAcceptedBooking(customer, slot);
        db.AddRange(customer, mechanic, firstBooking);
        await db.SaveChangesAsync();

        var repairs = new RepairService(db, new UndoService(db));
        var firstResult = await repairs.AssignMechanicAsync(
            firstBooking.Id,
            mechanic.Id,
            CancellationToken.None);
        db.RepairJobs.Add(secondBooking);
        await db.SaveChangesAsync();
        var secondResult = await repairs.AssignMechanicAsync(
            secondBooking.Id,
            mechanic.Id,
            CancellationToken.None);

        Assert.NotNull(firstResult.Value);
        Assert.Equal(409, secondResult.StatusCode);
        Assert.Contains("already occupies", secondResult.Error);
        Assert.Null(secondBooking.MechanicId);
    }

    [Fact]
    public async Task AssignMechanicAsync_RejectsAnotherMechanicForAnOccupiedTimeSlot()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var db = database.Context;
        var customer = new User { Name = "Test Customer", Email = "customer@example.test" };
        var firstMechanic = new Mechanic { Name = "First Mechanic", Specialty = "General" };
        var secondMechanic = new Mechanic { Name = "Second Mechanic", Specialty = "General" };
        var slot = new DateTime(2026, 1, 15, 9, 0, 0, DateTimeKind.Utc);
        var firstBooking = CreateAcceptedBooking(customer, slot);
        var secondBooking = CreateAcceptedBooking(customer, slot);
        db.AddRange(customer, firstMechanic, secondMechanic, firstBooking);
        await db.SaveChangesAsync();

        var repairs = new RepairService(db, new UndoService(db));
        var firstResult = await repairs.AssignMechanicAsync(
            firstBooking.Id,
            firstMechanic.Id,
            CancellationToken.None);
        db.RepairJobs.Add(secondBooking);
        await db.SaveChangesAsync();
        var secondResult = await repairs.AssignMechanicAsync(
            secondBooking.Id,
            secondMechanic.Id,
            CancellationToken.None);

        Assert.NotNull(firstResult.Value);
        Assert.Equal(409, secondResult.StatusCode);
        Assert.Null(secondBooking.MechanicId);
    }

    [Fact]
    public async Task AssignMechanicAsync_AllowsSameMechanicAtDifferentTimes()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var db = database.Context;
        var customer = new User { Name = "Test Customer", Email = "customer@example.test" };
        var mechanic = new Mechanic { Name = "Test Mechanic", Specialty = "General" };
        var firstBooking = CreateAcceptedBooking(
            customer,
            new DateTime(2026, 1, 15, 9, 0, 0, DateTimeKind.Utc));
        var secondBooking = CreateAcceptedBooking(
            customer,
            new DateTime(2026, 1, 15, 10, 0, 0, DateTimeKind.Utc));
        db.AddRange(customer, mechanic, firstBooking, secondBooking);
        await db.SaveChangesAsync();

        var repairs = new RepairService(db, new UndoService(db));

        var firstResult = await repairs.AssignMechanicAsync(
            firstBooking.Id,
            mechanic.Id,
            CancellationToken.None);
        var secondResult = await repairs.AssignMechanicAsync(
            secondBooking.Id,
            mechanic.Id,
            CancellationToken.None);

        Assert.NotNull(firstResult.Value);
        Assert.NotNull(secondResult.Value);
        Assert.Equal(mechanic.Id, firstBooking.MechanicId);
        Assert.Equal(mechanic.Id, secondBooking.MechanicId);
    }

    [Fact]
    public async Task UndoLatestAsync_RestoresPreviousInventoryPrice()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var db = database.Context;
        var item = new InventoryItem
        {
            Name = "Brake pads",
            Description = "Front axle",
            Price = 100m
        };
        db.InventoryItems.Add(item);
        await db.SaveChangesAsync();

        var undo = new UndoService(db);
        var inventory = new InventoryService(db, undo);
        var update = await inventory.UpdateAsync(
            item.Id,
            new InventoryDtos.InventoryItemUpdateRequest("Brake pads", "Front axle", 175m),
            CancellationToken.None);
        var result = await undo.UndoLatestAsync(CancellationToken.None);

        Assert.NotNull(update.Value);
        Assert.NotNull(result.Value);
        Assert.Equal(100m, item.Price);
        Assert.False((await undo.GetStateAsync(CancellationToken.None)).CanUndo);
    }

    [Fact]
    public async Task UndoLatestAsync_DoesNotOverwritePriceChangedAfterTheRecordedUpdate()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var db = database.Context;
        var item = new InventoryItem { Name = "Brake pads", Price = 100m };
        db.InventoryItems.Add(item);
        await db.SaveChangesAsync();

        var undo = new UndoService(db);
        var inventory = new InventoryService(db, undo);
        await inventory.UpdateAsync(
            item.Id,
            new InventoryDtos.InventoryItemUpdateRequest("Brake pads", null, 175m),
            CancellationToken.None);
        item.Price = 200m;
        await db.SaveChangesAsync();

        var result = await undo.UndoLatestAsync(CancellationToken.None);

        Assert.Equal(409, result.StatusCode);
        Assert.Equal(200m, (await db.InventoryItems.AsNoTracking().SingleAsync()).Price);
        Assert.True((await undo.GetStateAsync(CancellationToken.None)).CanUndo);
    }

    [Fact]
    public async Task UndoLatestAsync_ReturnsConflictWhenThereIsNothingToUndo()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var undo = new UndoService(database.Context);

        var result = await undo.UndoLatestAsync(CancellationToken.None);

        Assert.Equal(409, result.StatusCode);
        Assert.Null(result.Value);
    }

    private static RepairJob CreateAcceptedBooking(User customer, DateTime serviceDate)
    {
        return new RepairJob
        {
            Customer = customer,
            VehicleMake = "Test",
            VehicleModel = "Model",
            VehicleYear = "2024",
            VehicleRegistration = Guid.NewGuid().ToString("N")[..8],
            Service = "Inspection",
            ServiceDate = serviceDate,
            Status = RepairStatuses.Accepted
        };
    }

    private static RepairJob CreatePendingBooking(User customer, DateTime serviceDate, bool isPriority)
    {
        return new RepairJob
        {
            Customer = customer,
            VehicleMake = "Test",
            VehicleModel = "Model",
            VehicleYear = "2024",
            VehicleRegistration = Guid.NewGuid().ToString("N")[..8],
            Service = "Inspection",
            ServiceDate = serviceDate,
            IsPriority = isPriority,
            Status = RepairStatuses.Pending
        };
    }

    private sealed class SqliteTestDatabase : IAsyncDisposable
    {
        private readonly SqliteConnection _connection;

        private SqliteTestDatabase(SqliteConnection connection, AppDbContext context)
        {
            _connection = connection;
            Context = context;
        }

        public AppDbContext Context { get; }

        public static async Task<SqliteTestDatabase> CreateAsync()
        {
            var connection = new SqliteConnection("Data Source=:memory:");
            await connection.OpenAsync();
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseSqlite(connection)
                .Options;
            var context = new AppDbContext(options);
            await context.Database.EnsureCreatedAsync();
            return new SqliteTestDatabase(connection, context);
        }

        public async ValueTask DisposeAsync()
        {
            await Context.DisposeAsync();
            await _connection.DisposeAsync();
        }
    }
}
