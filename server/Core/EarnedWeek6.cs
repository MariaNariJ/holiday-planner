namespace Core;

public static class EarnedWeek6
{
    // One line per completed month, from start up to upTo
    public static List<EarnedMonth> Earned(
        DateOnly employmentStart,
        DateOnly upTo,
        ScheduleHours schedule,
        IEnumerable<RuleValue> rules)
    {
        var result = new List<EarnedMonth>();
        var month = new DateOnly(employmentStart.Year, employmentStart.Month, 1);

        while (true)
        {
            var lastDay = month.AddMonths(1).AddDays(-1);
            if (lastDay > upTo) break; // month not finished

            // Full-time hours per month
            var rate = HolidayRuleLookup.ValueOn(rules, HolidayRuleKeys.Week6HoursPerMonth, lastDay)
                       ?? throw new InvalidOperationException($"No week 6 rule on {lastDay}");

            var share = ShareOfMonthEmployed(employmentStart, month, lastDay);

            var fullTimeWeeklyHours = HolidayRuleLookup.ValueOn(
                rules, HolidayRuleKeys.FullTimeWeeklyHours, lastDay) ?? 37m;

            var fullTimeDayHours = fullTimeWeeklyHours / 5;

            // Same days for everyone
            var days = rate * share / fullTimeDayHours;

            // Part-time hours relative to the configured full-time week
            var hours = rate * schedule.WeeklyHours(lastDay) / fullTimeWeeklyHours * share;

            result.Add(new EarnedMonth(month, days, hours, UsableFrom(month), ExpiresOn(month)));
            month = month.AddMonths(1);
        }

        return result;
    }

    // Usable from 1 May next year
    public static DateOnly UsableFrom(DateOnly month) => new(month.Year + 1, 5, 1);

    // Expires 30 April the year after
    public static DateOnly ExpiresOn(DateOnly month) => new(month.Year + 2, 4, 30);

    // Share of month when starting in the middle of the month
    private static decimal ShareOfMonthEmployed(DateOnly employmentStart, DateOnly month, DateOnly lastDay)
    {
        if (employmentStart <= month) return 1m;
        decimal daysEmployed = lastDay.Day - employmentStart.Day + 1;
        return daysEmployed / lastDay.Day;
    }
}