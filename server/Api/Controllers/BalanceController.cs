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
    
    // GET api/liability?date=2027-05-01  (accounting and system owner)
    [HttpGet("api/liability")]
    [Authorize(Roles = "accounting,system_owner")]
    public async Task<ActionResult<LiabilityDto>> GetLiability([FromQuery] DateOnly? date)
    {
        var day = date ?? Today;
        var everyone = await balances.ForEveryone(day);

        var employees = everyone
            .Select(e => new EmployeeLiabilityDto(
                e.UserId,
                e.FullName,
                Math.Round(e.Balance.Weeks1To5.AvailableHours, 2),
                Math.Round(e.Balance.Week6.AvailableHours, 2)))
            .ToList();

        return Ok(new LiabilityDto(
            day,
            employees,
            employees.Sum(e => e.Weeks1To5Hours),
            employees.Sum(e => e.Week6Hours)));
    }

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
    
    // GET api/me/ledger?to=2027-05-01  (any logged-in user, own ledger)
    [HttpGet("api/me/ledger")]
    public Task<ActionResult<LedgerDto>> GetMyLedger([FromQuery] DateOnly? to) =>
        GetLedger(CurrentUserId, to);

    // GET api/users/{id}/ledger?to=2027-05-01  (accounting and system owner)
    [HttpGet("api/users/{id:guid}/ledger")]
    [Authorize(Roles = "accounting,system_owner")]
    public Task<ActionResult<LedgerDto>> GetLedgerForUser(Guid id, [FromQuery] DateOnly? to) =>
        GetLedger(id, to);

    private async Task<ActionResult<LedgerDto>> GetLedger(Guid userId, DateOnly? to)
    {
        var upTo = to ?? Today;
        var ledger = await balances.LedgerForUser(userId, upTo);

        if (ledger is null)
            return Problem(title: "User not found", statusCode: StatusCodes.Status404NotFound);

        return Ok(new LedgerDto(
            upTo,
            ledger.Weeks1To5.Select(m => ToDto(m)).ToList(),
            ledger.Week6.Select(m => ToDto(m)).ToList()));
    }

    private static LedgerMonthDto ToDto(LedgerMonth m) => new(
        m.Month,
        Math.Round(m.Earned, 2),
        Math.Round(m.Used, 2),
        Math.Round(m.Expired, 2),
        Math.Round(m.Transferred, 2),
        Math.Round(m.Balance, 2));
}