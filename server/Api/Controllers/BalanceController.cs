using System.Security.Claims;
using Api.Dtos;
using Api.Services;
using Core;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

[ApiController]
[Authorize]
public class BalanceController(BalanceService balances) : ControllerBase
{
    private static readonly TimeZoneInfo Danish = TimeZoneInfo.FindSystemTimeZoneById("Europe/Copenhagen");
    private static DateOnly Today => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(DateTime.UtcNow, Danish));

    private Guid CurrentUserId => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)
                                             ?? throw new UnauthorizedAccessException("User ID missing from JWT."));

    // GET api/me/balance?date=2027-05-01  (any logged-in user, own balance)
    [HttpGet("api/me/balance")]
    public Task<ActionResult<BalanceDto>> GetMine([FromQuery] DateOnly? date) =>
        Get(CurrentUserId, date);

    // GET api/users/{id}/balance?date=2027-05-01  (accounting and system owner)
    [HttpGet("api/users/{id:guid}/balance")]
    [Authorize(Roles = "accounting,system_owner")]
    public Task<ActionResult<BalanceDto>> GetForUser(Guid id, [FromQuery] DateOnly? date) =>
        Get(id, date);

    private async Task<ActionResult<BalanceDto>> Get(Guid userId, DateOnly? date)
    {
        var day = date ?? Today;
        var balance = await balances.ForUser(userId, day);

        if (balance is null)
            return Problem(title: "User not found", statusCode: StatusCodes.Status404NotFound);

        return Ok(new BalanceDto(day, ToDto(balance.Weeks1To5), ToDto(balance.Week6)));
    }

    private static AccountBalanceDto ToDto(AccountBalance a) => new(
        Math.Round(a.EarnedHours, 2),
        Math.Round(a.UsedHours, 2),
        Math.Round(a.PendingHours, 2),
        Math.Round(a.AvailableHours, 2),
        a.NextExpiry);
}