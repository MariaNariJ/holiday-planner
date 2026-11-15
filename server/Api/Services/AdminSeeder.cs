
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
        // Seed accounting account
        var email = configuration["SeedAdmin:Email"];
        var password = configuration["SeedAdmin:Password"];
        var fullName = configuration["SeedAdmin:FullName"];

        if (!string.IsNullOrWhiteSpace(email) &&
            !string.IsNullOrWhiteSpace(password) &&
            !string.IsNullOrWhiteSpace(fullName))
        {
            var exists = await db.Users.AnyAsync(u => u.Email == email);

            if (!exists)
            {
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

        // Seed temporary test employee
        var employeeEmail = configuration["SeedEmployee:Email"];
        var employeePassword = configuration["SeedEmployee:Password"];
        var employeeFullName = configuration["SeedEmployee:FullName"];

        if (!string.IsNullOrWhiteSpace(employeeEmail) &&
            !string.IsNullOrWhiteSpace(employeePassword) &&
            !string.IsNullOrWhiteSpace(employeeFullName))
        {
            var employeeExists = await db.Users.AnyAsync(
                u => u.Email == employeeEmail);

            if (!employeeExists)
            {
                var employee = new User
                {
                    Id = Guid.NewGuid(),
                    Email = employeeEmail,
                    FullName = employeeFullName,
                    Role = "employee",
                    EmploymentStart = DateOnly.FromDateTime(DateTime.UtcNow)
                };

                employee.PasswordHash =
                    passwordService.HashPassword(employee, employeePassword);

                await db.InsertAsync(employee);
            }
        }
    }
}
