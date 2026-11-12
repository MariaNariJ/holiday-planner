using Api.Dtos;
using Core;
using Infrastructure;
using Infrastructure.Entities;
using LinqToDB;
using LinqToDB.Async;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

// Employee endpoints
[ApiController]
[Route("api/holiday-requests")]
public class HolidayRequestsController(AppDataConnection db) : ControllerBase
{
    // TODO: Temporary until auth is ready. Replace with the logged-in user's id.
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

    [HttpPost]
    [ProducesResponseType<HolidayRequestDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<HolidayRequestDto>> Create(CreateHolidayRequestDto input)
    {
        if (input.ToDate < input.FromDate)
            return BadRequest("The last day must be on or after the first day.");

        // Public holidays don't cost holiday hours.
        var holidays = await db.PublicHolidays
            .Where(h => h.Date >= input.FromDate && h.Date <= input.ToDate)
            .Select(h => h.Date)
            .ToListAsync();

        // Hours are calculated on the server, never sent by the client.
        var (days, hours) = HolidayCalculator.Calculate(input.FromDate, input.ToDate, holidays.ToHashSet());

        if (days == 0)
            return BadRequest("The period contains no working days.");

        // TODO: Validate notice period, 6th week deadline and balance.

        var request = new HolidayRequest
        {
            Id = Guid.NewGuid(),
            UserId = CurrentUserId,
            Account = input.Account,
            FromDate = input.FromDate,
            ToDate = input.ToDate,
            Hours = hours,
            Status = "pending",
            Comment = input.Comment
        };

        await db.InsertAsync(request);

        var dto = new HolidayRequestDto(request.Id, request.Account, request.FromDate, request.ToDate, request.Hours, request.Status);
        return Created($"api/holiday-requests/{request.Id}", dto);
    }
}