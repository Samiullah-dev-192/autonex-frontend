using AutoNex.Api.Auth;
using AutoNex.Api.Data;
using AutoNex.Api.Dtos;
using AutoNex.Api.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace AutoNex.Api.Services;

public class AuthService
{
    private readonly AppDbContext _db;
    private readonly PasswordHasher<User> _passwordHasher;
    private readonly JwtTokenService _tokens;

    public AuthService(AppDbContext db, PasswordHasher<User> passwordHasher, JwtTokenService tokens)
    {
        _db = db;
        _passwordHasher = passwordHasher;
        _tokens = tokens;
    }

    public async Task<(AuthDtos.AuthResponse? Response, string? Error)> RegisterCustomerAsync(
        AuthDtos.RegisterRequest request,
        CancellationToken cancellationToken)
    {
        var name = request.Name.Trim();
        var email = NormalizeEmail(request.Email);
        if (name.Length is < 2 or > 100)
        {
            return (null, "Name must contain between 2 and 100 characters.");
        }

        if (!IsValidEmail(email))
        {
            return (null, "Enter a valid email address.");
        }

        if (request.Password.Length < 10 || request.Password.Length > 200)
        {
            return (null, "Password must contain between 10 and 200 characters.");
        }

        if (await _db.Users.AnyAsync(user => user.Email == email, cancellationToken))
        {
            return (null, "An account with that email already exists.");
        }

        var user = new User { Name = name, Email = email, Role = Roles.Customer };
        user.PasswordHash = _passwordHasher.HashPassword(user, request.Password);
        _db.Users.Add(user);
        await _db.SaveChangesAsync(cancellationToken);
        return (ToResponse(user), null);
    }

    public async Task<(AuthDtos.AuthResponse? Response, string? Error)> LoginAsync(
        AuthDtos.LoginRequest request,
        CancellationToken cancellationToken)
    {
        var email = NormalizeEmail(request.Email);
        var user = await _db.Users.SingleOrDefaultAsync(
            candidate => candidate.Email == email,
            cancellationToken);
        if (user is null ||
            _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.Password) ==
            PasswordVerificationResult.Failed)
        {
            return (null, "Email or password is incorrect.");
        }

        return (ToResponse(user), null);
    }

    private AuthDtos.AuthResponse ToResponse(User user)
    {
        return new AuthDtos.AuthResponse(
            _tokens.CreateToken(user),
            user.Id,
            user.Name,
            user.Email,
            user.Role);
    }

    private static string NormalizeEmail(string email)
    {
        return email.Trim().ToLowerInvariant();
    }

    private static bool IsValidEmail(string email)
    {
        return email.Length is > 3 and <= 254 &&
            System.Text.RegularExpressions.Regex.IsMatch(
                email,
                @"^[^@\s]+@[^@\s]+\.[^@\s]+$",
                System.Text.RegularExpressions.RegexOptions.CultureInvariant);
    }
}
