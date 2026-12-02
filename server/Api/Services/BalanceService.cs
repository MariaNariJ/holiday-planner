using Core;
using Infrastructure;
using LinqToDB;
using LinqToDB.Async;

namespace Api.Services;

// Loads everything the balance needs from the database and runs the calculator.
public class BalanceService(AppDataConnection db)
{
    // Returns null when the user does not exist.
    public async Task<Balance?> ForUser(Guid userId, DateOnly date)
    {
        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == userId);
        if (user is null) return null;

        var rules = (await db.HolidayRules.ToListAsync())
            .Select(r => new RuleValue(r.Key, r.Value, r.ValidFrom));

        var schedules = await db.WorkSchedules.Where(s => s.UserId == userId).ToListAsync();

        // Denied and cancelled requests don't count. The stored Hours are not used:
        // the calculator prices each day again from the schedule.
        var bookings = (await db.HolidayRequests
                .Where(r => r.UserId == userId && (r.Status == "approved" || r.Status == "pending"))
                .ToListAsync())
            .Select(r => new BookedHoliday(r.FromDate, r.ToDate, r.Account, r.Status == "pending"));

        // Public holidays and company days off cost nothing, same as in Create.
        var holidays = await db.PublicHolidays.Select(h => h.Date).ToListAsync();

        return BalanceCalculator.Calculate(
            date, user.EmploymentStart, WorkScheduleMapping.ToScheduleHours(schedules),
            rules, bookings, holidays.ToHashSet());
    }
}