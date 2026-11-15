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

    // GET api/approvals?status=pending
    [HttpGet]
    [ProducesResponseType<List<ApprovalDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<List<ApprovalDto>>> Get([FromQuery] string status = "pending")
    {
        if (status != "pending")
            return BadRequest("Only status=pending is supported for now.");

        var pending = await (
            from r in db.HolidayRequests
            join u in db.Users on r.UserId equals u.Id
            where r.Status == "pending"
            orderby r.CreatedAt
            select new ApprovalDto(
                r.Id, u.FullName, r.Account, r.FromDate, r.ToDate, r.Hours, r.Status, r.Comment))
            .ToListAsync();

        return Ok(pending);
    }

    // POST api/approvals/{id}/approve
    [HttpPost("{id:guid}/approve")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public Task<IActionResult> Approve(Guid id) => Decide(id, "approved");

    // POST api/approvals/{id}/deny
    [HttpPost("{id:guid}/deny")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public Task<IActionResult> Deny(Guid id) => Decide(id, "denied");

    private async Task<IActionResult> Decide(Guid id, string newStatus)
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
        await db.UpdateAsync(request);

        return NoContent();
    }
}