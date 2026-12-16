using Api.Dtos;
using Api.Services;
using Core;
using Infrastructure;
using Infrastructure.Entities;
using LinqToDB;
using LinqToDB.Async;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

// Reading users: accounting and system owner. Creating users: system owner only.
[ApiController]
[Route("api/users")]
public class UsersController(AppDataConnection db, PasswordService passwordService) : ControllerBase
{
    // "Today" must be the Danish date, because the server (Render) runs in UTC.
    private static DateOnly Today => DanishDate.Today;

    // GET api/users   (everyone except the system owner, sorted by name)
    [HttpGet]
    [Authorize(Roles = "accounting,system_owner")]
    [ProducesResponseType<List<UserDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<List<UserDto>>> GetAll()
    {
        var users = await db.Users
            .Where(u => u.Role != "system_owner")
            .OrderBy(u => u.FullName)
            .ToListAsync();

        var schedules = await db.WorkSchedules.ToListAsync();

        return Ok(users.Select(u => ToDto(u, schedules.Where(s => s.UserId == u.Id))).ToList());
    }

    // POST api/users
    [HttpPost]
    [Authorize(Roles = "system_owner")]
    [ProducesResponseType<UserDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<UserDto>> Create(CreateUserDto input)
    {
        // The first schedule follows the same rules as adding a period (#82) and starts on the first working day
        var scheduleInput = new CreateWorkScheduleDto(
            input.EmploymentStart,
            input.Schedule.Monday, input.Schedule.Tuesday, input.Schedule.Wednesday,
            input.Schedule.Thursday, input.Schedule.Friday);

        var errors = WorkScheduleInput.Validate(scheduleInput);
        if (input.Schedule is { Monday: null, Tuesday: null, Wednesday: null, Thursday: null, Friday: null })
            errors.Add("Choose at least one working day.");
        if (errors.Count > 0)
            return Problem(title: "Invalid user.", detail: string.Join(" ", errors), statusCode: 400);

        var email = input.Email.Trim().ToLowerInvariant();
        if (!email.EndsWith("@businessesbjerg.com"))
            return Problem(
                title: "Invalid email domain.",
                detail: "Email must end with @businessesbjerg.com.",
                statusCode: 400);
        if (await db.Users.AnyAsync(u => u.Email == email))
            return Problem(title: "Email already used.", detail: "A user with this email already exists.", statusCode: 409);

        // The database also allows only one accountant; checking here gives a clear message instead of a crash
        if (input.Role == "accounting" && await db.Users.AnyAsync(u => u.Role == "accounting"))
            return Problem(title: "Accountant already exists.", detail: "There can only be one accountant.", statusCode: 409);

        var user = new User
        {
            Id = Guid.NewGuid(),
            Email = email,
            FullName = input.FullName.Trim(),
            Role = input.Role,
            EmploymentStart = input.EmploymentStart,
            MustChangePassword = true,
        };
        user.PasswordHash = passwordService.HashPassword(user, input.TemporaryPassword);

        var schedule = WorkScheduleInput.ToEntity(user.Id, scheduleInput);

        // Both rows or neither: a user must never exist without a schedule
        await using (var transaction = await db.BeginTransactionAsync())
        {
            await db.InsertAsync(user);
            await db.InsertAsync(schedule);
            await transaction.CommitAsync();
        }

        return Created($"/api/users/{user.Id}", ToDto(user, [schedule]));
    }

    // Weekly hours come from the period that applies today, or the first period if none has started yet
    private static UserDto ToDto(User user, IEnumerable<WorkSchedule> schedules)
    {
        var ordered = schedules.OrderBy(s => s.ValidFrom).ToList();
        var current = ordered.LastOrDefault(s => s.ValidFrom <= Today) ?? ordered.FirstOrDefault();
        return new UserDto(user.Id, user.FullName, user.Email, user.Role, user.EmploymentStart, WeeklyHours(current));
    }

    private static decimal WeeklyHours(WorkSchedule? s) =>
        s is null
            ? 0m
            : Math.Round(
                WorkScheduleMapping.Hours(s.MonFrom, s.MonTo)
                + WorkScheduleMapping.Hours(s.TueFrom, s.TueTo)
                + WorkScheduleMapping.Hours(s.WedFrom, s.WedTo)
                + WorkScheduleMapping.Hours(s.ThuFrom, s.ThuTo)
                + WorkScheduleMapping.Hours(s.FriFrom, s.FriTo),
                2);
}