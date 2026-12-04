using Core;
using Infrastructure.Entities;

namespace Api.Services;

public static class WorkScheduleMapping
{
    // Turns the stored work schedule periods into the hours Core works with.
    public static ScheduleHours ToScheduleHours(IEnumerable<WorkSchedule> schedules) =>
        new(schedules.Select(ToPeriod));

    private static SchedulePeriod ToPeriod(WorkSchedule s) => new(
        s.ValidFrom,
        Hours(s.MonFrom, s.MonTo),
        Hours(s.TueFrom, s.TueTo),
        Hours(s.WedFrom, s.WedTo),
        Hours(s.ThuFrom, s.ThuTo),
        Hours(s.FriFrom, s.FriTo));

    // A day without times is a day off. Minutes are used so that 08:00-15:24 is exactly 7.4 h.
    // Does not round: round only when the value is shown in an API response.
    public static decimal Hours(TimeOnly? from, TimeOnly? to) =>
        from is null || to is null ? 0m : (decimal)(to.Value - from.Value).TotalMinutes / 60m;
    
    // The start and end of the working day on a date, from the schedule that applies then.
    // Both are null when there is no schedule yet, or the weekday is a day off.
    public static (TimeOnly? Start, TimeOnly? End) DayTimes(IEnumerable<WorkSchedule> schedules, DateOnly date)
    {
        var schedule = schedules
            .Where(s => s.ValidFrom <= date)
            .OrderByDescending(s => s.ValidFrom)
            .FirstOrDefault();

        if (schedule is null) return (null, null);

        return date.DayOfWeek switch
        {
            DayOfWeek.Monday => (schedule.MonFrom, schedule.MonTo),
            DayOfWeek.Tuesday => (schedule.TueFrom, schedule.TueTo),
            DayOfWeek.Wednesday => (schedule.WedFrom, schedule.WedTo),
            DayOfWeek.Thursday => (schedule.ThuFrom, schedule.ThuTo),
            DayOfWeek.Friday => (schedule.FriFrom, schedule.FriTo),
            _ => (null, null)
        };
    }
}