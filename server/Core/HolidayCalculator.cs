namespace Core;

public static class HolidayCalculator
{
    public static (int Days, decimal Hours) Calculate(
        DateOnly from, DateOnly to, ISet<DateOnly> publicHolidays, ScheduleHours schedule)
    {
        var days = 0;
        var hours = 0m;

        for (var date = from; date <= to; date = date.AddDays(1))
        {
            var dayHours = schedule.HoursOn(date);
            if (dayHours == 0 || publicHolidays.Contains(date)) continue;

            days++;
            hours += dayHours;
        }

        return (days, hours);
    }
}