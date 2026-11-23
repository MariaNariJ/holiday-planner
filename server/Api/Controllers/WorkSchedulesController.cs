using Api.Dtos;
using Api.Services;
using Infrastructure;
using LinqToDB;
using LinqToDB.Async;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace Api.Controllers;

// Reading and adding periods: accounting and system owner (case clarification).
[ApiController]
[Route("api/users/{userId:guid}/work-schedules")]
public class WorkSchedulesController(AppDataConnection db) : ControllerBase
{
    // If the system owner role gets another spelling in #84, change it here.
    private const string SystemOwnerRole = "system_owner";
    // Who may read and change schedules
    private const string ScheduleRoles = "accounting," + SystemOwnerRole;
    // "Today" must be the Danish date, because the server (Render) runs in UTC.
    private static readonly TimeZoneInfo Denmark =
        TimeZoneInfo.FindSystemTimeZoneById("Europe/Copenhagen");

    // GET api/users/{userId}/work-schedules   (newest period first)
    [HttpGet]
    [Authorize(Roles = ScheduleRoles)]
    [ProducesResponseType<List<WorkScheduleDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<List<WorkScheduleDto>>> Get(Guid userId)
    {
        var userExists = await db.Users.AnyAsync(u => u.Id == userId);
        if (!userExists)
            return NotFound();

        // A user without any schedule yet gets an empty list, not a 404.
        var schedules = await db.WorkSchedules
            .Where(s => s.UserId == userId)
            .ToListAsync();

        var today = DateOnly.FromDateTime(
            TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, Denmark));

        return Ok(WorkScheduleHistory.Build(schedules, today));
    }
    
    // GET api/me/work-schedules  (the logged-in user's own periods, newest first)
    // The leading "/" means this route ignores the controller's route above.
    [HttpGet("/api/me/work-schedules")]
    [Authorize]
    [ProducesResponseType<List<WorkScheduleDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<List<WorkScheduleDto>>> GetMine()
    {
        var userId = Guid.Parse(
            User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new UnauthorizedAccessException("User ID missing from JWT."));

        var schedules = await db.WorkSchedules
            .Where(s => s.UserId == userId)
            .ToListAsync();

        var today = DateOnly.FromDateTime(
            TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, Denmark));

        return Ok(WorkScheduleHistory.Build(schedules, today));
    }
    
    [HttpPost]
    [Authorize(Roles = ScheduleRoles)]
    [ProducesResponseType<WorkScheduleDto>(201)]
    [ProducesResponseType<ProblemDetails>(400)]
    [ProducesResponseType(404)]
    [ProducesResponseType<ProblemDetails>(409)]
    public async Task<ActionResult<WorkScheduleDto>> Create(Guid userId, CreateWorkScheduleDto input)
    {
        if (!await db.Users.AnyAsync(u => u.Id == userId))
            return NotFound();

        var errors = WorkScheduleInput.Validate(input);
        if (errors.Count > 0)
            return Problem(title: "Invalid work schedule.", detail: string.Join(" ", errors), statusCode: 400);

        // New periods can only be added at the end of the history, so old periods stay untouched.
        var hasSameOrLaterPeriod = await db.WorkSchedules
            .AnyAsync(s => s.UserId == userId && s.ValidFrom >= input.ValidFrom);
        if (hasSameOrLaterPeriod)
            return Problem(
                title: "Invalid start date.",
                detail: $"A period already starts on or after {input.ValidFrom:yyyy-MM-dd}. " +
                        "A new period must start after the latest existing one.",
                statusCode: 409);

        var schedule = WorkScheduleInput.ToEntity(userId, input);
        await db.InsertAsync(schedule);

        // Build the answer from the whole history, so validTo and isCurrent are correct.
        var all = await db.WorkSchedules.Where(s => s.UserId == userId).ToListAsync();
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, Denmark));
        var created = WorkScheduleHistory.Build(all, today).Single(p => p.Id == schedule.Id);

        return Created($"/api/users/{userId}/work-schedules", created);
    }
}