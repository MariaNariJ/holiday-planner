using Infrastructure;
using LinqToDB.Data;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class HealthController(AppDataConnection db) : ControllerBase
{
    [HttpGet("db")]
    public async Task<IActionResult> CheckDatabase()
    {
        var result = await db.ExecuteAsync<int>("SELECT 1");
        return Ok(new { database = result == 1 ? "ok" : "unexpected" });
    }
}