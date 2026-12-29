namespace AutoNex.Api.Models;

public class OperatingExpense
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Category { get; set; } = "";
    public string Description { get; set; } = "";
    public decimal Amount { get; set; }
    public DateTime ExpenseDate { get; set; } = DateTime.UtcNow;
    public Guid? MechanicId { get; set; }
    public Mechanic? Mechanic { get; set; }
    public string? MechanicName { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
