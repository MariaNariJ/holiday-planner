namespace Core;

public static class HolidayCalculator
{
    public static decimal HoursForDay(DayOfWeek day) => day switch
    {
        DayOfWeek.Saturday or DayOfWeek.Sunday => 0m,
        DayOfWeek.Friday => 7m,
        _ => 7.5m
    };

    public static (int Days, decimal Hours) Calculate(DateOnly from, DateOnly to, ISet<DateOnly> publicHolidays)
    {
        var days = 0;
        var hours = 0m;

        for (var date = from; date <= to; date = date.AddDays(1))
        {
            var dayHours = HoursForDay(date.DayOfWeek);
            if (dayHours == 0 || publicHolidays.Contains(date)) continue;

            days++;
            hours += dayHours;
        }

        return (days, hours);
    }
}