using Api.Dtos;
using Infrastructure;
using Infrastructure.Entities;
using LinqToDB;
using LinqToDB.Async;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;

namespace Api.Controllers;

// Reading: everyone who is logged in. Changing: system owner only.
[ApiController]
[Authorize]
[Route("api/public-holidays")]
public class PublicHolidaysController(AppDataConnection db, NagerDateClient nager) : ControllerBase
{
    // GET api/public-holidays?year=2027   (public holidays and company days off, by date)
    [HttpGet]
    public async Task<ActionResult<List<PublicHolidayDto>>> Get([FromQuery] int year)
    {
        if (!IsValidYear(year))
            return BadRequest("year must be between 2000 and 2100.");

        var from = new DateOnly(year, 1, 1);
        var to = new DateOnly(year, 12, 31);

        var holidays = await db.PublicHolidays
            .Where(h => h.Date >= from && h.Date <= to)
            .OrderBy(h => h.Date)
            .Select(h => new PublicHolidayDto(h.Id, h.Date, h.Name, h.Kind))
            .ToListAsync();

        return Ok(holidays);
    }

    // POST api/public-holidays/import?year=2027
    [HttpPost("import")]
    [Authorize(Roles = "system_owner")]
    public async Task<ActionResult<ImportResultDto>> Import([FromQuery] int year)
    {
        if (!IsValidYear(year))
            return BadRequest("year must be between 2000 and 2100.");

        List<NagerHoliday> fetched;
        try
        {
            fetched = await nager.GetDanishHolidays(year);
        }
        catch (HttpRequestException)
        {
            return StatusCode(StatusCodes.Status502BadGateway, "Could not fetch holidays from Nager.Date.");
        }

        var from = new DateOnly(year, 1, 1);
        var to = new DateOnly(year, 12, 31);

        // Dates we already have in OUR database for this year (public or company)
        var existingDates = (await db.PublicHolidays
                .Where(h => h.Date >= from && h.Date <= to)
                .Select(h => h.Date)
                .ToListAsync())
            .ToHashSet();

        var newHolidays = fetched
            .Where(h => h.Types.Contains("Public"))        // only legal public holidays (not bank days etc.)
            .GroupBy(h => h.Date).Select(g => g.First())   // one holiday per date
            .Where(h => !existingDates.Contains(h.Date))   // skip dates that already exist
            .Select(h => new PublicHoliday
            {
                Id = Guid.NewGuid(),
                Date = h.Date,
                Name = h.LocalName,
                Kind = "public"
            })
            .ToList();

        foreach (var holiday in newHolidays)
            await db.InsertAsync(holiday);

        return Ok(new ImportResultDto(newHolidays.Count));
    }

    // POST api/public-holidays/company   body: { "date": "2026-12-24", "name": "Christmas Eve" }
    [HttpPost("company")]
    [Authorize(Roles = "system_owner")]
    [ProducesResponseType<PublicHolidayDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<PublicHolidayDto>> AddCompanyDay(CreateCompanyDayDto input)
    {
        var name = input.Name.Trim();
        if (name.Length == 0)
            return Problem(title: "Invalid day off.", detail: "Enter a name.", statusCode: 400);

        // The date column is unique, so a day can only be one thing
        if (await db.PublicHolidays.AnyAsync(h => h.Date == input.Date))
            return Problem(title: "Date already used.",
                detail: $"{input.Date:d MMM yyyy} is already a public holiday or a company day off.",
                statusCode: 409);

        var day = new PublicHoliday
        {
            Id = Guid.NewGuid(),
            Date = input.Date,
            Name = name,
            Kind = "company"
        };
        await db.InsertAsync(day);

        return Created($"/api/public-holidays/{day.Id}", new PublicHolidayDto(day.Id, day.Date, day.Name, day.Kind));
    }

    // DELETE api/public-holidays/{id}   (only company days; public holidays are set by law)
    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "system_owner")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> DeleteCompanyDay(Guid id)
    {
        var day = await db.PublicHolidays.FirstOrDefaultAsync(h => h.Id == id);
        if (day is null)
            return NotFound();

        if (day.Kind != "company")
            return Problem(title: "Not a company day off.",
                detail: "Public holidays can't be removed.", statusCode: 409);

        await db.DeleteAsync(day);
        return NoContent();
    }

    private static bool IsValidYear(int year) => year is >= 2000 and <= 2100;
}