namespace Core;

// One period of a work schedule: hours per weekday, from ValidFrom until the next period starts.
public record SchedulePeriod(
    DateOnly ValidFrom,
    decimal Monday,
    decimal Tuesday,
    decimal Wednesday,
    decimal Thursday,
    decimal Friday)
{
    public decimal HoursOn(DayOfWeek day) => day switch
    {
        DayOfWeek.Monday => Monday,
        DayOfWeek.Tuesday => Tuesday,
        DayOfWeek.Wednesday => Wednesday,
        DayOfWeek.Thursday => Thursday,
        DayOfWeek.Friday => Friday,
        _ => 0m
    };

    public decimal WeeklyHours => Monday + Tuesday + Wednesday + Thursday + Friday;
}

public class ScheduleHours(IEnumerable<SchedulePeriod> periods)
{
    // Used when an employee has no schedule at all.
    private static readonly SchedulePeriod DefaultWeek = new(DateOnly.MinValue, 7.5m, 7.5m, 7.5m, 7.5m, 7m);

    private readonly List<SchedulePeriod> sorted = periods.OrderBy(p => p.ValidFrom).ToList();

    public decimal HoursOn(DateOnly date) => PeriodOn(date)?.HoursOn(date.DayOfWeek) ?? 0m;

    public decimal WeeklyHours(DateOnly date) => PeriodOn(date)?.WeeklyHours ?? 0m;

    private SchedulePeriod? PeriodOn(DateOnly date)
    {
        if (sorted.Count == 0) return DefaultWeek;
        return sorted.LastOrDefault(p => p.ValidFrom <= date);
    }
}