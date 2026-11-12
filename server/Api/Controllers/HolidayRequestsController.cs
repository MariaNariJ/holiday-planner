using Api.Dtos;
using Infrastructure;
using LinqToDB.Async;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

[ApiController]
[Route("api/holiday-requests")]
public class HolidayRequestsController(AppDataConnection db) : ControllerBase
{
    // Temporary: the seed employee. Replaced by the logged-in user when auth is ready.
    private static readonly Guid CurrentUserId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    [HttpGet("mine")]
    public async Task<ActionResult<List<HolidayRequestDto>>> GetMine()
    {
        var requests = await db.HolidayRequests
            .Where(r => r.UserId == CurrentUserId)
            .OrderByDescending(r => r.FromDate)
            .Select(r => new HolidayRequestDto(r.Id, r.Account, r.FromDate, r.ToDate, r.Hours, r.Status))
            .ToListAsync();

        return Ok(requests);
    }
}