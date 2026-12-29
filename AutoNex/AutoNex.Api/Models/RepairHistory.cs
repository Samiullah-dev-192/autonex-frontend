namespace AutoNex.Api.Models;

public class RepairHistory
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid RepairJobId { get; set; }
    public RepairJob RepairJob { get; set; } = null!;
    public string Message { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
