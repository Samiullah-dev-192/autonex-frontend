namespace AutoNex.Api.Models;

public class Mechanic
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "";
    public string Specialty { get; set; } = "";
    public bool IsActive { get; set; } = true;
    public ICollection<RepairJob> RepairJobs { get; set; } = new List<RepairJob>();
}
