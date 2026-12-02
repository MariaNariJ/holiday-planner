using System.Security.Claims;
using Api.Dtos;
using Infrastructure;
using LinqToDB;
using LinqToDB.Async;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

// Accounting decides on employees' requests to cancel an approved holiday.
[ApiController]
[Authorize(Roles = "accounting")]
[Route("api/cancellation-requests")]
public class CancellationRequestsController(AppDataConnection db) : ControllerBase
{
    private Guid CurrentAccountingUserId =>
        Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)
                   ?? throw new UnauthorizedAccessException("User ID missing from JWT."));

    // GET api/cancellation-requests?status=pending   (default)
    // GET api/cancellation-requests?status=handled   (approved and denied)
    [HttpGet]
    [ProducesResponseType<List<CancellationRequestDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<List<CancellationRequestDto>>> Get([FromQuery] string status = "pending")
    {
        string[] statuses = status switch
        {
            "pending" => ["pending"],
            "handled" => ["approved", "denied"],
            _ => []
        };

        if (statuses.Length == 0)
            return BadRequest("Status must be 'pending' or 'handled'.");

        var query =
            from c in db.CancellationRequests
            join r in db.HolidayRequests on c.HolidayRequestId equals r.Id
            join u in db.Users on r.UserId equals u.Id
            where statuses.Contains(c.Status)
            select new { c, r, u };

        // Pending: oldest first. Handled: most recently decided first.
        var ordered = status == "handled"
            ? query.OrderByDescending(x => x.c.DecidedAt)
            : query.OrderBy(x => x.c.CreatedAt);

        var result = await ordered
            .Select(x => new CancellationRequestDto(
                x.c.Id, x.r.Id, x.u.FullName, x.r.Account, x.r.FromDate, x.r.ToDate, x.r.Hours,
                x.c.Status, x.c.CreatedAt, x.c.DecidedAt, x.c.DecisionComment))
            .ToListAsync();

        return Ok(result);
    }

    // POST api/cancellation-requests/{id}/approve   (cancels the holiday)
    [HttpPost("{id:guid}/approve")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public Task<IActionResult> Approve(Guid id) => Decide(id, "approved");

    // POST api/cancellation-requests/{id}/deny   (the holiday stays approved)
    // optional body: { "comment": "reason" }
    [HttpPost("{id:guid}/deny")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Deny(Guid id, [FromBody] DenyRequestDto? request = null)
    {
        // An empty or whitespace-only reason counts as "no reason".
        var reason = request?.Comment?.Trim();
        if (string.IsNullOrEmpty(reason))
            reason = null;

        if (reason is { Length: > 500 })
            return BadRequest("The reason can be at most 500 characters.");

        return await Decide(id, "denied", reason);
    }

    private async Task<IActionResult> Decide(Guid id, string newStatus, string? decisionComment = null)
    {
        var cancellation = await db.CancellationRequests.FirstOrDefaultAsync(c => c.Id == id);

        if (cancellation is null)
            return NotFound();

        // Only pending cancellation requests can be decided. Decided ones are final.
        if (cancellation.Status != "pending")
            return Conflict("Only pending cancellation requests can be approved or denied.");

        var holiday = await db.HolidayRequests.FirstAsync(r => r.Id == cancellation.HolidayRequestId);

        if (newStatus == "approved")
        {
            // The holiday may have started since the request was sent. It can never be cancelled then.
            var today = DateOnly.FromDateTime(DateTime.Today);
            if (holiday.Status != "approved" || holiday.FromDate <= today)
                return Conflict("The holiday has started or is no longer approved, so it cannot be cancelled.");
        }

        // Both changes succeed together or not at all.
        await using var transaction = await db.BeginTransactionAsync();

        cancellation.Status = newStatus;
        cancellation.DecidedBy = CurrentAccountingUserId;
        cancellation.DecidedAt = DateTime.UtcNow;
        cancellation.DecisionComment = decisionComment;
        await db.UpdateAsync(cancellation);

        if (newStatus == "approved")
        {
            holiday.Status = "cancelled";
            await db.UpdateAsync(holiday);
        }

        await transaction.CommitAsync();

        return NoContent();
    }
}