using System.Security.Claims;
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

[ApiController]
[Authorize]
[Route("api/transfer-requests")]
public class TransferRequestsController(AppDataConnection db, BalanceService balances) : ControllerBase
{
    private Guid CurrentUserId =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id)
            ? id
            : throw new UnauthorizedAccessException();

    // The employee's own requests, newest first.
    [HttpGet("mine")]
    public async Task<ActionResult<List<TransferRequestDto>>> Mine()
    {
        var userId = CurrentUserId;
        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == userId);
        if (user is null) return Unauthorized();

        var requests = await db.TransferRequests
            .Where(r => r.RequestedBy == userId)
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync();

        return requests.Select(r => ToDto(r, user.FullName)).ToList();
    }

    [HttpPost]
    [Authorize(Roles = "employee")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<TransferRequestDto>> Create(CreateTransferRequestDto dto)
    {
        var userId = CurrentUserId;
        var today = DanishDate.Today;

        if (dto.Account != BalanceCalculator.Weeks1To5Account && dto.Account != BalanceCalculator.Week6Account)
            return BadRequest("Account must be 'weeks_1_5' or 'week_6'.");
        if (dto.Hours <= 0)
            return BadRequest("Hours must be greater than zero.");

        var check = await balances.CheckTransfer(userId, today);
        if (check is null) return Unauthorized();

        if (check.MaxDays <= 0)
            return BadRequest("Transfers of unused holiday are not turned on.");

        var isWeek6 = dto.Account == BalanceCalculator.Week6Account;
        var available = isWeek6 ? check.Week6Hours : check.Weeks1To5Hours;
        if (dto.Hours > available)
            return BadRequest("You cannot transfer more hours than you have available.");

        var deadlineMonth = isWeek6
            ? check.Week6DeadlineMonth
            : check.Weeks1To5DeadlineMonth;

        var deadline = new DateOnly(
            today.Year,
            deadlineMonth,
            DateTime.DaysInMonth(today.Year, deadlineMonth));

        if (today >= deadline)
        {
            var accountName = isWeek6 ? "Week 6" : "Weeks 1-5";

            return BadRequest(
                $"{accountName} must be transferred before {deadline:d MMMM}.");
        }

        var nextExpiry = await balances.NextTransferableExpiry(
            userId, dto.Account, today);

        if (nextExpiry is null)
            return BadRequest("There is no unused holiday eligible for transfer.");

        var expiresOn = nextExpiry.Value;
        if (!isWeek6)
        {
            var schedules = await db.WorkSchedules
                .Where(s => s.UserId == userId)
                .ToListAsync();

            var schedule = WorkScheduleMapping.ToScheduleHours(schedules);
            var dayHours = schedule.WeeklyHours(expiresOn) / 5;

            var transferredHours = await db.TransferRequests
                .Where(r => r.RequestedBy == userId
                            && r.Account == dto.Account
                            && r.ExpiresOn == expiresOn
                            && r.Status == "approved")
                .SumAsync(r => (decimal?)r.Hours) ?? 0m;

            var maxHours = Math.Round(check.MaxDays * dayHours, 2);

            if (transferredHours + dto.Hours > maxHours)
                return BadRequest(
                    $"You can transfer at most {check.MaxDays} days in total from weeks 1-5 per holiday period.");
        }

        // Only holiday that would otherwise expire on that date can be moved
        var expiring = Math.Round(await balances.ExpiringHours(userId, dto.Account, expiresOn) ?? 0m, 2);
        if (dto.Hours > expiring)
            return BadRequest($"You can transfer at most {expiring} hours: that is what is left of the holiday that expires on {expiresOn:dd-MM-yyyy}.");
        var alreadyPending = await db.TransferRequests.AnyAsync(r =>
            r.RequestedBy == userId && r.Account == dto.Account && r.Status == "pending");
        if (alreadyPending)
            return Conflict("You already have a pending transfer request for this account.");

        var user = await db.Users.FirstAsync(u => u.Id == userId);
        var request = new TransferRequest
        {
            Id = Guid.NewGuid(),
            RequestedBy = userId,
            Account = dto.Account,
            Hours = dto.Hours,
            ExpiresOn = expiresOn,
            Status = "pending",
            CreatedAt = DateTime.UtcNow
        };
        await db.InsertAsync(request);

        return StatusCode(StatusCodes.Status201Created, ToDto(request, user.FullName));
    }
    
    // Accounting: pending requests (oldest first) or handled ones (latest decision first).
    [HttpGet]
    [Authorize(Roles = "accounting")]
    public async Task<ActionResult<List<TransferRequestDto>>> List([FromQuery] string? status)
    {
        string[] statuses;
        if (status == "pending") statuses = ["pending"];
        else if (status == "handled") statuses = ["approved", "denied"];
        else return BadRequest("Status must be 'pending' or 'handled'.");

        var query = db.TransferRequests.Where(r => statuses.Contains(r.Status));
        var ordered = status == "pending"
            ? query.OrderBy(r => r.CreatedAt)
            : query.OrderByDescending(r => r.DecidedAt);

        var requests = await ordered.ToListAsync();
        var userIds = requests.Select(r => r.RequestedBy).Distinct().ToList();
        var names = await db.Users
            .Where(u => userIds.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => u.FullName);

        return requests.Select(r => ToDto(r, names[r.RequestedBy])).ToList();
    }

    [HttpPost("{id:guid}/approve")]
    [Authorize(Roles = "accounting")]
    public async Task<IActionResult> Approve(Guid id)
    {
        var request = await db.TransferRequests.FirstOrDefaultAsync(r => r.Id == id);

        // The employee may have booked holiday since asking, so check again before moving anything
        if (request is { Status: "pending" })
        {
            var expiring = Math.Round(
                await balances.ExpiringHours(request.RequestedBy, request.Account, request.ExpiresOn) ?? 0m, 2);
            if (request.Hours > expiring)
                return Conflict($"Only {expiring} hours are left that expire on {request.ExpiresOn:dd-MM-yyyy}. Deny the request, or ask the employee for a smaller one.");
        }

        return await Decide(id, "approved", null);
    }

    [HttpPost("{id:guid}/deny")]
    [Authorize(Roles = "accounting")]
    public async Task<IActionResult> Deny(Guid id, [FromBody] DenyRequestDto? dto = null)
    {
        var comment = dto?.Comment?.Trim();
        if (string.IsNullOrEmpty(comment)) comment = null;
        if (comment is { Length: > 500 })
            return BadRequest("The reason can be at most 500 characters.");

        return await Decide(id, "denied", comment);
    }

    private async Task<IActionResult> Decide(Guid id, string status, string? comment)
    {
        var request = await db.TransferRequests.FirstOrDefaultAsync(r => r.Id == id);
        if (request is null) return NotFound();
        if (request.Status != "pending")
            return Conflict("Only pending requests can be approved or denied.");

        request.Status = status;
        request.DecidedBy = CurrentUserId;
        request.DecidedAt = DateTime.UtcNow;
        request.DecisionComment = comment;
        await db.UpdateAsync(request);

        return NoContent();
    }

    private static TransferRequestDto ToDto(TransferRequest r, string employeeName) =>
        new(r.Id, employeeName, r.Account, r.Hours, r.ExpiresOn, r.Status, r.CreatedAt, r.DecidedAt, r.DecisionComment);
}