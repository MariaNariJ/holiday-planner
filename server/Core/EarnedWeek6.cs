namespace Core;

// Week 6 hours earned in one month
public record EarnedWeek6Month(DateOnly Month, decimal Hours, DateOnly UsableFrom, DateOnly ExpiresOn);

public static class EarnedWeek6
{
    // Full-time week
    private const decimal FullTimeWeeklyHours = 37m;

    // One line per completed month, from start up to upTo
    public static List<EarnedWeek6Month> Earned(
        DateOnly employmentStart,
        DateOnly upTo,
        ScheduleHours schedule,
        IEnumerable<RuleValue> rules)
    {
        var result = new List<EarnedWeek6Month>();
        var month = new DateOnly(employmentStart.Year, employmentStart.Month, 1);

        while (true)
        {
            var lastDay = month.AddMonths(1).AddDays(-1);
            if (lastDay > upTo) break; // month not finished

            // Full-time hours per month
            var rate = HolidayRuleLookup.ValueOn(rules, HolidayRuleKeys.Week6HoursPerMonth, lastDay)
                       ?? throw new InvalidOperationException($"No week 6 rule on {lastDay}");

            // Part-time: rate × weekly hours / 37
            var hours = rate * schedule.WeeklyHours(lastDay) / FullTimeWeeklyHours
                        * ShareOfMonthEmployed(employmentStart, month, lastDay);

            result.Add(new EarnedWeek6Month(month, hours, UsableFrom(month), ExpiresOn(month)));
            month = month.AddMonths(1);
        }

        return result;
    }

    // Earned in year Y: usable from 1 May Y+1
    public static DateOnly UsableFrom(DateOnly month) => new(month.Year + 1, 5, 1);

    // ...until 30 Apr Y+2
    public static DateOnly ExpiresOn(DateOnly month) => new(month.Year + 2, 4, 30);

    // Share of month when starting in the middle of the month
    private static decimal ShareOfMonthEmployed(DateOnly employmentStart, DateOnly month, DateOnly lastDay)
    {
        if (employmentStart <= month) return 1m;
        decimal daysEmployed = lastDay.Day - employmentStart.Day + 1;
        return daysEmployed / lastDay.Day;
    }
}