using Core;
using Infrastructure;
using Infrastructure.Entities;
using LinqToDB;
using LinqToDB.Async;

namespace Api.Services;

public static class AdminSeeder
{
    public static async Task SeedAsync(
        AppDataConnection db,
        PasswordService passwordService,
        IConfiguration configuration)
    {
        var email = configuration["SeedOwner:Email"];
        var password = configuration["SeedOwner:Password"];
        var fullName = configuration["SeedOwner:FullName"];

        if (string.IsNullOrWhiteSpace(email) ||
            string.IsNullOrWhiteSpace(password) ||
            string.IsNullOrWhiteSpace(fullName))
        {
            return;
        }

        var exists = await db.Users.AnyAsync(u => u.Role == "system_owner");

        if (exists)
            return;

        var user = new User
        {
            Id = Guid.NewGuid(),
            Email = email,
            FullName = fullName,
            Role = "system_owner",
            EmploymentStart = DanishDate.Today
        };

        user.PasswordHash = passwordService.HashPassword(user, password);

        await db.InsertAsync(user);
    }
}