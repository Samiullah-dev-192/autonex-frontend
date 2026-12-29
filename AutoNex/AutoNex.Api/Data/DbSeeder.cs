using AutoNex.Api.Auth;
using AutoNex.Api.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace AutoNex.Api.Data;

public static class DbSeeder
{
    public static async Task SeedInitialAdminAsync(
        AppDbContext db,
        PasswordHasher<User> passwordHasher,
        IConfiguration configuration,
        CancellationToken cancellationToken)
    {
        var email = configuration["InitialAdmin:Email"]?.Trim().ToLowerInvariant();
        var password = configuration["InitialAdmin:Password"];
        var name = configuration["InitialAdmin:Name"]?.Trim();
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            return;
        }

        if (password.Length < 10)
        {
            throw new InvalidOperationException("Initial admin password must contain at least 10 characters.");
        }

        var admin = await db.Users.SingleOrDefaultAsync(
            user => user.Email == email,
            cancellationToken);
        if (admin is not null && admin.Role != Roles.Admin)
        {
            throw new InvalidOperationException("The configured initial admin email belongs to a non-admin account.");
        }

        if (admin is null)
        {
            var existingAdmins = await db.Users
                .Where(user => user.Role == Roles.Admin)
                .Take(2)
                .ToListAsync(cancellationToken);
            if (existingAdmins.Count > 1)
            {
                throw new InvalidOperationException(
                    "Multiple admin accounts exist; configure an existing admin email before changing credentials.");
            }

            if (existingAdmins.Count == 0)
            {
                admin = new User();
                db.Users.Add(admin);
            }
            else
            {
                admin = existingAdmins[0];
            }
        }

        admin.Name = string.IsNullOrWhiteSpace(name) ? "AutoNex Admin" : name;
        admin.Email = email;
        admin.Role = Roles.Admin;
        admin.PasswordHash = passwordHasher.HashPassword(admin, password);
        await db.SaveChangesAsync(cancellationToken);
    }
}
