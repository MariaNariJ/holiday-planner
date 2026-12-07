using Api.Dtos;
using Infrastructure;
using LinqToDB;
using LinqToDB.Async;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;

namespace Api.Controllers;

// Accounting endpoints
[ApiController]
[Authorize(Roles = "accounting")]
[Route("api/approvals")]
public class ApprovalsController(AppDataConnection db) : ControllerBase
{
    private Guid CurrentAccountingUserId =>
        Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)
                   ?? throw new UnauthorizedAccessException("User ID missing from JWT."));

    // GET api/approvals?status=pending   (default)
    // GET api/approvals?status=handled   (approved and denied)
    [HttpGet]
    [ProducesResponseType<List<ApprovalDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<List<ApprovalDto>>> Get([FromQuery] string status = "pending")
    {
        // "handled" is not a database status. It means the requests accounting has decided on.
        string[] statuses = status switch
        {
            "pending" => ["pending"],
            "handled" => ["approved", "denied"],
            _ => []
        };

        if (statuses.Length == 0)
            return BadRequest("Status must be 'pending' or 'handled'.");

        var query =
            from r in db.HolidayRequests
            join u in db.Users on r.UserId equals u.Id
            where statuses.Contains(r.Status)
            select new { r, u };

        // Pending: oldest request first. Handled: most recently decided first.
        var ordered = status == "handled"
            ? query.OrderByDescending(x => x.r.DecidedAt)
            : query.OrderBy(x => x.r.CreatedAt);

        var requests = await ordered
            .Select(x => new ApprovalDto(
                x.r.Id, x.u.FullName, x.r.Account, x.r.FromDate, x.r.ToDate, x.r.Hours, x.r.Status,
                x.r.Comment, x.r.DecidedAt, x.r.DecisionComment, x.r.FromTime, x.r.ToTime))
            .ToListAsync();

        return Ok(requests);
    }

    // POST api/approvals/{id}/approve
    [HttpPost("{id:guid}/approve")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public Task<IActionResult> Approve(Guid id) => Decide(id, "approved");

    // POST api/approvals/{id}/deny   (optional body: { "comment": "reason" })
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
        var request = await db.HolidayRequests.FirstOrDefaultAsync(r => r.Id == id);

        if (request is null)
            return NotFound();

        // Only pending requests can be decided. Approved, denied and cancelled ones are final.
        if (request.Status != "pending")
            return Conflict("Only pending requests can be approved or denied.");

        request.Status = newStatus;
        request.DecidedBy = CurrentAccountingUserId;
        request.DecidedAt = DateTime.UtcNow;
        request.DecisionComment = decisionComment;
        await db.UpdateAsync(request);

        return NoContent();
    }
}