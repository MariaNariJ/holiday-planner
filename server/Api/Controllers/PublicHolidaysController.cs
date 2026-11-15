using Api.Dtos;
using Infrastructure;
using Infrastructure.Entities;
using LinqToDB;
using LinqToDB.Async;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;

namespace Api.Controllers;

[ApiController]
[Authorize]
[Route("api/public-holidays")]
public class PublicHolidaysController(AppDataConnection db, NagerDateClient nager) : ControllerBase
{
    // GET api/public-holidays?year=2027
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
            .Select(h => new PublicHolidayDto(h.Date, h.Name))
            .ToListAsync();

        return Ok(holidays);
    }

    // POST api/public-holidays/import?year=2027
    [HttpPost("import")]
    [Authorize(Roles = "accounting")]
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

        // Dates we already have in OUR database for this year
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
                Name = h.LocalName
            })
            .ToList();

        foreach (var holiday in newHolidays)
            await db.InsertAsync(holiday);

        return Ok(new ImportResultDto(newHolidays.Count));
    }

    private static bool IsValidYear(int year) => year is >= 2000 and <= 2100;
}