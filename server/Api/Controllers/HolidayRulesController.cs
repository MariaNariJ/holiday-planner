using Api.Dtos;
using Infrastructure;
using LinqToDB;
using LinqToDB.Async;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

// Everyone logged in can read the rules. Changing them comes in the next task (system owner only).
[ApiController]
[Authorize]
[Route("api/holiday-rules")]
public class HolidayRulesController(AppDataConnection db) : ControllerBase
{
    // "Today" must be the Danish date, because the server (Render) runs in UTC.
    private static readonly TimeZoneInfo Denmark = TimeZoneInfo.FindSystemTimeZoneById("Europe/Copenhagen");
    private static DateOnly Today => DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, Denmark));

    // GET api/holiday-rules   (every value of every rule, grouped by rule, newest first)
    [HttpGet]
    [ProducesResponseType<List<HolidayRuleDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<List<HolidayRuleDto>>> GetAll()
    {
        var rows = await db.HolidayRules.ToListAsync();
        var today = Today;
        var result = new List<HolidayRuleDto>();

        foreach (var group in rows.GroupBy(r => r.Key).OrderBy(g => g.Key))
        {
            var oldestFirst = group.OrderBy(r => r.ValidFrom).ToList();

            for (var i = 0; i < oldestFirst.Count; i++)
            {
                var rule = oldestFirst[i];
                // A value ends the day before the next one starts
                DateOnly? validTo = i + 1 < oldestFirst.Count ? oldestFirst[i + 1].ValidFrom.AddDays(-1) : null;
                var isCurrent = rule.ValidFrom <= today && (validTo is null || today <= validTo);

                result.Add(new HolidayRuleDto(rule.Id, rule.Key, rule.Value, rule.ValidFrom, validTo, isCurrent));
            }
        }

        // Inside each rule: newest value first
        return Ok(result.OrderBy(r => r.Key).ThenByDescending(r => r.ValidFrom).ToList());
    }
}