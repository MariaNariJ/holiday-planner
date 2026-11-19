using Api.Dtos;
using Api.Services;
using Infrastructure;
using LinqToDB;
using LinqToDB.Async;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

// Accounting endpoints
[ApiController]
[Authorize(Roles = "accounting")]
[Route("api/users/{userId:guid}/work-schedules")]
public class WorkSchedulesController(AppDataConnection db) : ControllerBase
{
    // "Today" must be the Danish date, because the server (Render) runs in UTC.
    private static readonly TimeZoneInfo Denmark =
        TimeZoneInfo.FindSystemTimeZoneById("Europe/Copenhagen");

    // GET api/users/{userId}/work-schedules   (newest period first)
    [HttpGet]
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
}