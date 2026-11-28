using Digisign.Server.Common.Auth;
using Digisign.Server.Domain.Entities;
using Digisign.Server.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Digisign.Server.Data;

public static class DataSeeder
{
    public static async Task SeedAsync(IServiceProvider services, IConfiguration configuration)
    {
        var adminEmail = configuration["Seed:AdminEmail"];
        var adminPassword = configuration["Seed:AdminPassword"];

        if (string.IsNullOrWhiteSpace(adminEmail) || string.IsNullOrWhiteSpace(adminPassword))
        {
            return;
        }

        var db = services.GetRequiredService<AppDbContext>();

        var normalizedEmail = adminEmail.Trim().ToLowerInvariant();
        var adminExists = await db.Users.AnyAsync(u => u.Email == normalizedEmail);
        if (adminExists)
        {
            return;
        }

        db.Users.Add(new User
        {
            Id = Guid.NewGuid(),
            CustomerId = null,
            Email = normalizedEmail,
            PasswordHash = PasswordHasher.Hash(adminPassword),
            Role = UserRole.Admin,
            IsActive = true,
            Created = DateTimeOffset.UtcNow
        });

        await db.SaveChangesAsync();
    }
}
