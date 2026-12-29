namespace AutoNex.Api.Models;

public class AdminUndoAction
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string ActionType { get; set; } = "";
    public string Description { get; set; } = "";
    public Guid EntityId { get; set; }
    public string BeforeJson { get; set; } = "";
    public string AfterJson { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public bool IsUndone { get; set; }
    public DateTime? UndoneAt { get; set; }
}
