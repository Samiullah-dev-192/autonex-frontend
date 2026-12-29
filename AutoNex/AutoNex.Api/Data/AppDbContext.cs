using AutoNex.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace AutoNex.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Mechanic> Mechanics => Set<Mechanic>();
    public DbSet<RepairJob> RepairJobs => Set<RepairJob>();
    public DbSet<RepairHistory> RepairHistories => Set<RepairHistory>();
    public DbSet<InventoryItem> InventoryItems => Set<InventoryItem>();
    public DbSet<InventoryPurchase> InventoryPurchases => Set<InventoryPurchase>();
    public DbSet<OperatingExpense> OperatingExpenses => Set<OperatingExpense>();
    public DbSet<AdminUndoAction> AdminUndoActions => Set<AdminUndoAction>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>()
            .HasIndex(user => user.Email)
            .IsUnique();

        modelBuilder.Entity<InventoryItem>()
            .Property(item => item.Name)
            .UseCollation("NOCASE");
        modelBuilder.Entity<InventoryItem>()
            .HasIndex(item => item.Name)
            .IsUnique();

        modelBuilder.Entity<InventoryPurchase>()
            .HasOne(purchase => purchase.InventoryItem)
            .WithMany()
            .HasForeignKey(purchase => purchase.InventoryItemId)
            .OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<InventoryPurchase>()
            .HasIndex(purchase => purchase.PurchasedAt);

        modelBuilder.Entity<OperatingExpense>()
            .HasOne(expense => expense.Mechanic)
            .WithMany()
            .HasForeignKey(expense => expense.MechanicId)
            .OnDelete(DeleteBehavior.SetNull);
        modelBuilder.Entity<OperatingExpense>()
            .HasIndex(expense => expense.ExpenseDate);

        modelBuilder.Entity<AdminUndoAction>()
            .HasIndex(action => new { action.IsUndone, action.CreatedAt });

        modelBuilder.Entity<RepairJob>()
            .HasOne(job => job.Customer)
            .WithMany()
            .HasForeignKey(job => job.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<RepairJob>()
            .HasOne(job => job.Mechanic)
            .WithMany(mechanic => mechanic.RepairJobs)
            .HasForeignKey(job => job.MechanicId)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<RepairJob>()
            .HasMany(job => job.History)
            .WithOne(history => history.RepairJob)
            .HasForeignKey(history => history.RepairJobId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<RepairJob>()
            .HasIndex(job => new { job.Status, job.IsPriority, job.CreatedAt });
        modelBuilder.Entity<RepairJob>()
            .HasIndex(job => job.AcceptedAt);
    }
}
