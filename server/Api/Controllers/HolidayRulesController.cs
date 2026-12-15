using Api.Dtos;
using Infrastructure;
using LinqToDB;
using LinqToDB.Async;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Core;
using Infrastructure.Entities;

namespace Api.Controllers;

// Reading the rules: everyone logged in. Adding a new value: system owner only.
[ApiController]
[Authorize]
[Route("api/holiday-rules")]
public class HolidayRulesController(AppDataConnection db) : ControllerBase
{
    // "Today" must be the Danish date, because the server (Render) runs in UTC.
    private static DateOnly Today => DanishDate.Today;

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
    // POST api/holiday-rules   body: { "key": "weeks_1_5_days_per_month", "value": 2.16, "validFrom": "2027-01-01" }
    [HttpPost]
    [Authorize(Roles = "system_owner")]
    [ProducesResponseType<HolidayRuleDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<HolidayRuleDto>> Add(CreateHolidayRuleDto input)
    {
        if (!HolidayRuleKeys.All.Contains(input.Key))
            return Problem(title: "Unknown rule.", detail: $"'{input.Key}' is not a holiday rule.", statusCode: 400);
        if (input.Key is HolidayRuleKeys.MainHolidayDays
            or HolidayRuleKeys.NoticeMonthsMainHoliday
            or HolidayRuleKeys.NoticeMonthsOtherHoliday)
        {
            if (input.Value != Math.Truncate(input.Value))
                return Problem(title: "Invalid rule value.",
                    detail: "This rule must be a whole number.",
                    statusCode: 400);
        }

        if (input.Key == HolidayRuleKeys.MainHolidayDays && input.Value < 1)
            return Problem(title: "Invalid rule value.",
                detail: "The main holiday duration must be at least one day.",
                statusCode: 400);

        if (input.Key == HolidayRuleKeys.FullTimeWeeklyHours &&
            (input.Value <= 0 || input.Value > 168))
            return Problem(title: "Invalid rule value.",
                detail: "Full-time weekly hours must be greater than 0 and no more than 168.",
                statusCode: 400);

        if (input.Key is HolidayRuleKeys.Weeks1To5EarningStartMonth
            or HolidayRuleKeys.Week6EarningStartMonth
            or HolidayRuleKeys.MainHolidayStartMonth
            or HolidayRuleKeys.MainHolidayEndMonth
            or HolidayRuleKeys.Weeks1To5TransferDeadlineMonth
            or HolidayRuleKeys.Week6TransferDeadlineMonth)
        {
            if (input.Value != Math.Truncate(input.Value)
                || input.Value < 1 || input.Value > 12)
                return Problem(title: "Invalid rule value.",
                    detail: "The month must be a whole number between 1 and 12.",
                    statusCode: 400);
        }

        if (input.Key == HolidayRuleKeys.Weeks1To5UsageMonths
            && input.Value < 12)
            return Problem(title: "Invalid rule value.",
                detail: "The usage period for weeks 1-5 must be at least 12 months.",
                statusCode: 400);
        if (input.Key is HolidayRuleKeys.Weeks1To5UsageMonths
            or HolidayRuleKeys.Week6UsageMonths)
        {
            if (input.Value != Math.Truncate(input.Value)
                || input.Value < 1 || input.Value > 36)
                return Problem(title: "Invalid rule value.",
                    detail: "The usage period must be between 1 and 36 whole months.",
                    statusCode: 400);
        }

        if (input.Key == HolidayRuleKeys.Week6UsageDelayMonths)
        {
            if (input.Value != Math.Truncate(input.Value)
                || input.Value < 0 || input.Value > 12)
                return Problem(title: "Invalid rule value.",
                    detail: "The usage delay must be between 0 and 12 whole months.",
                    statusCode: 400);
        }
        // A new value may never change the past
        if (input.ValidFrom <= Today)
            return Problem(title: "Invalid start date.",
                detail: "A new value must start after today, so past holiday is never recalculated.",
                statusCode: 400);

        // Like work schedule periods: a new value can only be added after the newest one
        if (await db.HolidayRules.AnyAsync(r => r.Key == input.Key && r.ValidFrom >= input.ValidFrom))
            return Problem(title: "Invalid start date.",
                detail: $"This rule already has a value from {input.ValidFrom:d MMM yyyy} or later.",
                statusCode: 409);

        var rule = new HolidayRule
        {
            Id = Guid.NewGuid(),
            Key = input.Key,
            Value = input.Value,
            ValidFrom = input.ValidFrom,
        };
        await db.InsertAsync(rule);

        // The new value is always the newest one, so it has no end date and hasn't started yet
        return Created("/api/holiday-rules", new HolidayRuleDto(rule.Id, rule.Key, rule.Value, rule.ValidFrom, null, false));
    }
    [HttpPost("preset")]
    [Authorize(Roles = "system_owner")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> ApplyPreset(ApplyHolidayPresetDto input)
    {
        var values = HolidayRulePresets.GetValues(input.Preset);

        if (values is null)
            return Problem(
                title: "Unknown preset.",
                statusCode: 400);

        if (input.ValidFrom <= Today)
            return Problem(
                title: "Invalid start date.",
                detail: "A preset must start after today.",
                statusCode: 400);

        using var transaction = await db.BeginTransactionAsync();

        if (await db.HolidayRules.AnyAsync(r => r.ValidFrom >= input.ValidFrom))
            return Problem(
                title: "Invalid start date.",
                detail: "A holiday rule already has a value from this date or later.",
                statusCode: 409);

        foreach (var (key, value) in values)
        {
            await db.InsertAsync(new HolidayRule
            {
                Id = Guid.NewGuid(),
                Key = key,
                Value = value,
                ValidFrom = input.ValidFrom
            });
        }

        await transaction.CommitAsync();

        return NoContent();
    }
}