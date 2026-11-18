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
        var email = configuration["SeedAdmin:Email"];
        var password = configuration["SeedAdmin:Password"];
        var fullName = configuration["SeedAdmin:FullName"];

        if (string.IsNullOrWhiteSpace(email) ||
            string.IsNullOrWhiteSpace(password) ||
            string.IsNullOrWhiteSpace(fullName))
        {
            return;
        }

        var exists = await db.Users.AnyAsync(u => u.Email == email);

        if (exists)
            return;

        var user = new User
        {
            Id = Guid.NewGuid(),
            Email = email,
            FullName = fullName,
            Role = "accounting",
            EmploymentStart = DateOnly.FromDateTime(DateTime.UtcNow)
        };

        user.PasswordHash = passwordService.HashPassword(user, password);

        await db.InsertAsync(user);
    }
}