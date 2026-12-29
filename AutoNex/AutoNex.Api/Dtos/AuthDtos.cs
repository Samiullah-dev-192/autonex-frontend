namespace AutoNex.Api.Dtos;

public class AuthDtos
{
    public sealed record RegisterRequest(string Name, string Email, string Password);
    public sealed record LoginRequest(string Email, string Password);
    public sealed record AuthResponse(string Token, Guid UserId, string Name, string Email, string Role);
}
