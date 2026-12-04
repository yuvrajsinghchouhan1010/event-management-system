using EventManagement.Api.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EventManagement.Api.Data;

public static class DbInitializer
{
    public static async Task InitializeAsync(
        AppDbContext db,
        IPasswordHasher<User> passwordHasher,
        IConfiguration configuration,
        ILogger logger)
    {
        await db.Database.EnsureCreatedAsync();

        var hasSuperAdmin = await db.Users.AnyAsync(u => u.Role == Roles.SuperAdmin);
        if (hasSuperAdmin)
        {
            return;
        }

        var email = configuration["SeedAdmin:Email"]?.Trim().ToLowerInvariant();
        var password = configuration["SeedAdmin:Password"];
        var name = configuration["SeedAdmin:Name"]?.Trim();

        if (string.IsNullOrWhiteSpace(email))
        {
            email = "admin@meridianevents.com";
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            name = "Yuvraj Singh";
        }

        if (string.IsNullOrWhiteSpace(password))
        {
            logger.LogWarning(
                "No SeedAdmin:Password configured and no SuperAdmin exists in database. " +
                "Set SeedAdmin__Password in configuration/environment to seed the initial SuperAdmin.");
            return;
        }

        var admin = new User
        {
            Id = Guid.NewGuid(),
            Name = name,
            Email = email,
            Role = Roles.SuperAdmin
        };
        admin.PasswordHash = passwordHasher.HashPassword(admin, password);

        db.Users.Add(admin);
        await db.SaveChangesAsync();
        logger.LogInformation("Seeded initial SuperAdmin account: {Email}", email);
    }
}
