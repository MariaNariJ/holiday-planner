using Api.Dtos;
using Core;
using Infrastructure;
using Infrastructure.Entities;
using LinqToDB;
using LinqToDB.Async;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Api.Services;
using Microsoft.AspNetCore.Authorization;

namespace Api.Controllers;

// Employee endpoints
[ApiController]
[Authorize]
[Route("api/holiday-requests")]
public class HolidayRequestsController(AppDataConnection db, BalanceService balances) : ControllerBase
{
    private Guid CurrentUserId =>
        Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)
                   ?? throw new UnauthorizedAccessException("User ID missing from JWT."));

    // Errors as JSON, so the form can show them
    private BadRequestObjectResult Error(string message) =>
        BadRequest(new { errors = new[] { message } });

    [HttpGet("mine")]
    public async Task<ActionResult<List<HolidayRequestDto>>> GetMine()
    {
        var requests = await db.HolidayRequests
            .Where(r => r.UserId == CurrentUserId)
            .OrderByDescending(r => r.FromDate)
            .ToListAsync();

        var ids = requests.Select(r => r.Id).ToList();
        var cancellations = await db.CancellationRequests
            .Where(c => ids.Contains(c.HolidayRequestId))
            .ToListAsync();

        // Latest cancellation per holiday
        var latest = cancellations
            .GroupBy(c => c.HolidayRequestId)
            .ToDictionary(g => g.Key, g => g.OrderByDescending(c => c.CreatedAt).First());

        var result = requests
            .Select(r =>
            {
                latest.TryGetValue(r.Id, out var c);
                return ToDto(r, c);
            })
            .ToList();

        return Ok(result);
    }

    [HttpPost]
    [Authorize(Roles = "employee")]
    [ProducesResponseType<HolidayRequestDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<HolidayRequestDto>> Create(CreateHolidayRequestDto input)
    {
        if (input.ToDate < input.FromDate)
            return Error("The last day must be on or after the first day.");

        // Part of a day: both times or neither, and only on a single day.
        if ((input.FromTime is null) != (input.ToTime is null))
            return Error("Give both a from time and a to time, or neither.");

        if (input.FromTime is not null && input.ToDate != input.FromDate)
            return Error("A part day can only be requested for a single day.");

        // No overlap with own pending or approved holiday
        var overlaps = await db.HolidayRequests.AnyAsync(r =>
            r.UserId == CurrentUserId
            && (r.Status == "pending" || r.Status == "approved")
            && r.FromDate <= input.ToDate
            && r.ToDate >= input.FromDate);

        if (overlaps)
            return Error("You already have holiday on some of these days.");

        // Public holidays don't cost holiday hours.
        var holidays = (await db.PublicHolidays
            .Where(h => h.Date >= input.FromDate && h.Date <= input.ToDate)
            .Select(h => h.Date)
            .ToListAsync()).ToHashSet();

        // The hours follow the employee's work schedule.
        var schedules = await db.WorkSchedules.Where(s => s.UserId == CurrentUserId).ToListAsync();
        var schedule = WorkScheduleMapping.ToScheduleHours(schedules);

        int days;
        decimal hours;

        if (input.FromTime is { } fromTime && input.ToTime is { } toTime)
        {
            // Part of a day: the hours follow the times, checked against that day's working hours.
            var (dayStart, dayEnd) = WorkScheduleMapping.DayTimes(schedules, input.FromDate);
            var partDay = PartDayCalculator.Calculate(
                input.FromDate, fromTime, toTime, dayStart, dayEnd, holidays);

            if (!partDay.IsValid)
                return Error(partDay.Error!);

            days = 1;
            hours = Math.Round(partDay.Hours, 2);
        }
        else
        {
            // Hours are calculated on the server, never sent by the client.
            (days, hours) = HolidayCalculator.Calculate(
                input.FromDate, input.ToDate, holidays, schedule);
        }

        if (days == 0)
            return Error("The period contains no working days.");

        // The real balance, as if this request already existed.
        var check = await balances.CheckNewRequest(CurrentUserId,
            new BookedHoliday(input.FromDate, input.ToDate, input.Account, IsPending: true, FromTime: input.FromTime, ToTime: input.ToTime));

        if (check is null)
            return Problem(title: "User not found", statusCode: StatusCodes.Status404NotFound);

        var today = DanishDate.Today;
        var rules = await balances.GetValidationRules(today);

        var errors = HolidayRules.Validate(
            input.Account, input.FromDate, input.ToDate,
            days, check, today, rules);

        if (errors.Count > 0)
            return BadRequest(new { errors });

        var request = new HolidayRequest
        {
            Id = Guid.NewGuid(),
            UserId = CurrentUserId,
            Account = input.Account,
            FromDate = input.FromDate,
            ToDate = input.ToDate,
            Hours = hours,
            Status = "pending",
            Comment = input.Comment,
            FromTime = input.FromTime,
            ToTime = input.ToTime
        };

        await db.InsertAsync(request);

        return Created($"api/holiday-requests/{request.Id}", ToDto(request));
    }

    [HttpPost("{id:guid}/cancel")]
    [Authorize(Roles = "employee")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Cancel(Guid id)
    {
        // Only find the request if it belongs to the current user.
        var request = await db.HolidayRequests
            .FirstOrDefaultAsync(r => r.Id == id && r.UserId == CurrentUserId);

        if (request is null)
            return NotFound();

        // Approved or denied requests are already decided by accounting.
        if (request.Status != "pending")
            return BadRequest("Only pending requests can be cancelled.");

        request.Status = "cancelled";
        await db.UpdateAsync(request);

        return NoContent();
    }

    // An approved holiday can only be cancelled through accounting, and only before it starts.
    [HttpPost("{id:guid}/cancellation-request")]
    [Authorize(Roles = "employee")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> RequestCancellation(Guid id)
    {
        // Only find the holiday if it belongs to the current user.
        var request = await db.HolidayRequests
            .FirstOrDefaultAsync(r => r.Id == id && r.UserId == CurrentUserId);

        if (request is null)
            return NotFound();

        if (request.Status != "approved")
            return BadRequest("Only approved holidays can be cancelled with a cancellation request.");

        // A holiday that starts today has started.
        var today = DanishDate.Today;
        if (request.FromDate <= today)
            return BadRequest("A holiday that has started cannot be cancelled.");

        var alreadyPending = await db.CancellationRequests
            .AnyAsync(c => c.HolidayRequestId == id && c.Status == "pending");

        if (alreadyPending)
            return Conflict("A cancellation request is already pending for this holiday.");

        await db.InsertAsync(new CancellationRequest
        {
            Id = Guid.NewGuid(),
            HolidayRequestId = id,
            RequestedBy = CurrentUserId,
            Status = "pending"
        });

        return NoContent();
    }

    private static HolidayRequestDto ToDto(HolidayRequest r, CancellationRequest? c = null) =>
        new(r.Id, r.Account, r.FromDate, r.ToDate, r.Hours, r.Status,
            r.Comment, r.DecisionComment, r.FromTime, r.ToTime, c?.Status, c?.DecisionComment);
}