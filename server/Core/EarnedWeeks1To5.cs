namespace Core;

// Holiday earned in one month for the weeks 1–5 account.
public record EarnedMonth(DateOnly Month, decimal Days, decimal Hours, DateOnly UsableFrom, DateOnly ExpiresOn,  bool IsTransfer = false);

public static class EarnedWeeks1To5
{
    // One line per completed month, from the employment start up to and including upTo.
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
            if (lastDay > upTo) break; // this month is not finished yet

            var rate = HolidayRuleLookup.ValueOn(rules, HolidayRuleKeys.Weeks1To5DaysPerMonth, lastDay)
                       ?? throw new InvalidOperationException($"No weeks 1–5 rule on {lastDay}");

            var days = rate * ShareOfMonthEmployed(employmentStart, month, lastDay);
            var hours = days * schedule.WeeklyHours(lastDay) / 5;

            // Usable straight away
            result.Add(new EarnedMonth(month, days, hours, month, ExpiresOn(month)));
            month = month.AddMonths(1);
        }

        return result;
    }

    // Earning year is 1 Sep – 31 Aug; it can be used until 31 Dec the year after.
    public static DateOnly ExpiresOn(DateOnly month)
    {
        var earningYearStart = month.Month >= 9 ? month.Year : month.Year - 1;
        return new DateOnly(earningYearStart + 1, 12, 31);
    }

    private static decimal ShareOfMonthEmployed(DateOnly employmentStart, DateOnly month, DateOnly lastDay)
    {
        if (employmentStart <= month) return 1m; // employed the whole month
        decimal daysEmployed = lastDay.Day - employmentStart.Day + 1;
        return daysEmployed / lastDay.Day;
    }
}