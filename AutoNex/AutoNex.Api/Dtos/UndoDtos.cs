namespace AutoNex.Api.Dtos;

public static class UndoDtos
{
    public sealed record UndoStateResponse(bool CanUndo, string? Description, DateTime? CreatedAt);
    public sealed record UndoActionResponse(string Message, DateTime CreatedAt);
}
