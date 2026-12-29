using System.Text;
using System.Security.Cryptography;
using AutoNex.Api.Auth;
using AutoNex.Api.Data;
using AutoNex.Api.Models;
using AutoNex.Api.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllers();

var connectionString = builder.Configuration.GetConnectionString("Default")
    ?? throw new InvalidOperationException("Configure ConnectionStrings:Default for the SQLite database.");
var jwtKey = builder.Configuration["Jwt:Key"];
if (string.IsNullOrWhiteSpace(jwtKey) && builder.Environment.IsDevelopment())
{
    var localData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
    if (string.IsNullOrWhiteSpace(localData))
    {
        throw new InvalidOperationException("The local application data folder is unavailable.");
    }

    var keyDirectory = Path.Combine(localData, "AutoNex");
    Directory.CreateDirectory(keyDirectory);
    var keyPath = Path.Combine(keyDirectory, "development-jwt-key");
    if (File.Exists(keyPath))
    {
        jwtKey = File.ReadAllText(keyPath);
    }
    else
    {
        jwtKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
        File.WriteAllText(keyPath, jwtKey);
    }
}
if (string.IsNullOrWhiteSpace(jwtKey))
{
    throw new InvalidOperationException("Set Jwt:Key using user secrets or an environment variable.");
}
if (Encoding.UTF8.GetByteCount(jwtKey) < 32)
{
    throw new InvalidOperationException("Jwt:Key must contain at least 32 UTF-8 bytes.");
}
builder.Configuration["Jwt:Key"] = jwtKey;

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(connectionString));
builder.Services.AddScoped<PasswordHasher<User>>();
builder.Services.AddScoped<JwtTokenService>();
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<RepairService>();
builder.Services.AddScoped<InventoryService>();
builder.Services.AddScoped<FinanceService>();
builder.Services.AddScoped<UndoService>();

var jwtIssuer = builder.Configuration["Jwt:Issuer"] ?? "AutoNex";
var jwtAudience = builder.Configuration["Jwt:Audience"] ?? "AutoNexUsers";
builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtIssuer,
            ValidateAudience = true,
            ValidAudience = jwtAudience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30),
            RoleClaimType = System.Security.Claims.ClaimTypes.Role,
            NameClaimType = System.Security.Claims.ClaimTypes.Name
        };
    });
builder.Services.AddAuthorization();
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
    ?? ["http://127.0.0.1:4173", "http://localhost:4173", "http://127.0.0.1:5501", "http://localhost:5501"];
builder.Services.AddCors(options => options.AddPolicy("Frontend", policy =>
    policy.WithOrigins(allowedOrigins).AllowAnyHeader().AllowAnyMethod()));

var app = builder.Build();
var frontendRoot = Path.GetFullPath(Path.Combine(
    app.Environment.ContentRootPath,
    "..",
    "..",
    "autonex-frontend"));
if (app.Environment.IsDevelopment() && Directory.Exists(frontendRoot))
{
    var frontendFiles = new PhysicalFileProvider(frontendRoot);
    app.UseDefaultFiles(new DefaultFilesOptions { FileProvider = frontendFiles });
    app.UseStaticFiles(new StaticFileOptions { FileProvider = frontendFiles });
}
app.UseDefaultFiles();
app.UseStaticFiles();
app.UseCors("Frontend");
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

await using (var scope = app.Services.CreateAsyncScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync();
    await DbSeeder.SeedInitialAdminAsync(
        db,
        scope.ServiceProvider.GetRequiredService<PasswordHasher<User>>(),
        app.Configuration,
        CancellationToken.None);
}

app.Run();

public partial class Program { }
