namespace AutoNex.Api.Models;

public class RepairJob
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CustomerId { get; set; }
    public User Customer { get; set; } = null!;
    public string VehicleMake { get; set; } = "";
    public string VehicleModel { get; set; } = "";
    public string VehicleYear { get; set; } = "";
    public string VehicleRegistration { get; set; } = "";
    public string Service { get; set; } = "";
    public string PartsJson { get; set; } = "[]";
    public string PartsCostJson { get; set; } = "[]";
    public decimal Estimate { get; set; }
    public decimal FinalCost { get; set; }
    public bool IsPriority { get; set; }
    public DateTime ServiceDate { get; set; }
    public string Status { get; set; } = RepairStatuses.Pending;
    public Guid? MechanicId { get; set; }
    public Mechanic? Mechanic { get; set; }
    public int ProgressStage { get; set; }
    public int TotalStages { get; set; } = 9;
    public DateTime? EstimatedCompletion { get; set; }
    public DateTime? AcceptedAt { get; set; }
    public string? ExtraWorkDescription { get; set; }
    public decimal? ExtraWorkAmount { get; set; }
    public string? ExtraWorkNote { get; set; }
    public string? ApprovalStatus { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public ICollection<RepairHistory> History { get; set; } = new List<RepairHistory>();
}

public static class RepairStatuses
{
    public const string Pending = "Pending";
    public const string Accepted = "Accepted";
    public const string Rejected = "Rejected";
    public const string CheckedIn = "CheckedIn";
    public const string InProgress = "InProgress";
    public const string AwaitingApproval = "AwaitingApproval";
    public const string ReadyForPickup = "ReadyForPickup";
    public const string Completed = "Completed";
}
