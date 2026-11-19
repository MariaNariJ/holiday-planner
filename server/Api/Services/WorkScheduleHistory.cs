using System.Globalization;
using Api.Dtos;
using Infrastructure.Entities;

namespace Api.Services;

// Turns the stored schedule rows of one user into the list the API returns.
public static class WorkScheduleHistory
{
    // Newest period first. A period ends the day before the next one starts,
    // and the period that applies on "today" is marked as current.
    public static List<WorkScheduleDto> Build(IEnumerable<WorkSchedule> schedules, DateOnly today)
    {
        var oldestFirst = schedules.OrderBy(s => s.ValidFrom).ToList();
        var result = new List<WorkScheduleDto>();

        for (var i = 0; i < oldestFirst.Count; i++)
        {
            var period = oldestFirst[i];

            DateOnly? validTo = i + 1 < oldestFirst.Count
                ? oldestFirst[i + 1].ValidFrom.AddDays(-1)
                : null;

            var isCurrent = period.ValidFrom <= today && (validTo is null || today <= validTo);

            result.Add(new WorkScheduleDto(
                period.Id,
                period.ValidFrom,
                validTo,
                isCurrent,
                Day(period.MonFrom, period.MonTo),
                Day(period.TueFrom, period.TueTo),
                Day(period.WedFrom, period.WedTo),
                Day(period.ThuFrom, period.ThuTo),
                Day(period.FriFrom, period.FriTo)));
        }

        result.Reverse();
        return result;
    }

    // A day without times is null. Times are written as "HH:mm", e.g. "08:00".
    private static WeekdayHoursDto? Day(TimeOnly? from, TimeOnly? to) =>
        from is null || to is null
            ? null
            : new WeekdayHoursDto(
                from.Value.ToString("HH:mm", CultureInfo.InvariantCulture),
                to.Value.ToString("HH:mm", CultureInfo.InvariantCulture));
}