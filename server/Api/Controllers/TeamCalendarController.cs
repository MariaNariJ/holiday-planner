using Api.Dtos;
using Infrastructure;
using LinqToDB;
using LinqToDB.Async;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

// Who is away; all can see it
[ApiController]
[Authorize]
[Route("api/team-calendar")]
public class TeamCalendarController(AppDataConnection db) : ControllerBase
{
    // About three months
    private const int MaxDays = 93;

    // GET api/team-calendar?from=2027-03-01&to=2027-03-31
    [HttpGet]
    [ProducesResponseType<List<TeamMemberDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<List<TeamMemberDto>>> Get([FromQuery] DateOnly from, [FromQuery] DateOnly to)
    {
        if (from > to)
            return BadRequest("'from' must be on or before 'to'.");

        if (to.DayNumber - from.DayNumber > MaxDays)
            return BadRequest($"The period can be at most {MaxDays} days.");

        // Every employee gets a row, also without holiday
        var employees = await db.Users
            .Where(u => u.Role == "employee")
            .OrderBy(u => u.FullName)
            .ToListAsync();

        // Approved and pending that touch the period
        var requests = await db.HolidayRequests
            .Where(r => (r.Status == "approved" || r.Status == "pending")
                        && r.FromDate <= to && r.ToDate >= from)
            .ToListAsync();

        var byEmployee = requests.ToLookup(r => r.UserId);

        var result = employees
            .Select(u => new TeamMemberDto(
                u.Id,
                u.FullName,
                byEmployee[u.Id]
                    .OrderBy(r => r.FromDate)
                    .Select(r => new TeamAbsenceDto(r.FromDate, r.ToDate, r.Status))
                    .ToList()))
            .ToList();

        return Ok(result);
    }
}