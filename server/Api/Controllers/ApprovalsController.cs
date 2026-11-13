using Api.Dtos;
using Infrastructure;
using LinqToDB.Async;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

// Accounting endpoints
// TODO: Add [Authorize(Roles = "accounting")] when login is ready (#5).
[ApiController]
[Route("api/approvals")]
public class ApprovalsController(AppDataConnection db) : ControllerBase
{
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
}