namespace Core;

public static class HolidayPeriods
{
    private static int GetValue(
        IEnumerable<RuleValue> rules,
        string key,
        DateOnly date,
        int defaultValue)
    {
        return (int)(HolidayRuleLookup.ValueOn(rules, key, date)
                     ?? defaultValue);
    }

    private static DateOnly EarningYearStart(
        DateOnly date, int startMonth)
    {
        var year = date.Month >= startMonth
            ? date.Year
            : date.Year - 1;

        return new DateOnly(year, startMonth, 1);
    }

    public static DateOnly Weeks1To5ExpiresOn(
        DateOnly month, IEnumerable<RuleValue> rules)
    {
        var date = month.AddMonths(1).AddDays(-1);

        var startMonth = GetValue(rules,
            HolidayRuleKeys.Weeks1To5EarningStartMonth, date, 9);

        var usageMonths = GetValue(rules,
            HolidayRuleKeys.Weeks1To5UsageMonths, date, 16);

        return EarningYearStart(month, startMonth)
            .AddMonths(usageMonths).AddDays(-1);
    }

    public static DateOnly Week6UsableFrom(
        DateOnly month, IEnumerable<RuleValue> rules)
    {
        var date = month.AddMonths(1).AddDays(-1);

        var startMonth = GetValue(rules,
            HolidayRuleKeys.Week6EarningStartMonth, date, 1);

        var delay = GetValue(rules,
            HolidayRuleKeys.Week6UsageDelayMonths, date, 4);

        return EarningYearStart(month, startMonth)
            .AddMonths(12 + delay);
    }

    public static DateOnly Week6ExpiresOn(
        DateOnly month, IEnumerable<RuleValue> rules)
    {
        var date = month.AddMonths(1).AddDays(-1);

        var usageMonths = GetValue(rules,
            HolidayRuleKeys.Week6UsageMonths, date, 12);

        return Week6UsableFrom(month, rules)
            .AddMonths(usageMonths).AddDays(-1);
    }
    public static bool IsMainHolidayMonth(
        DateOnly date, int startMonth, int endMonth)
    {
        return startMonth <= endMonth
            ? date.Month >= startMonth && date.Month <= endMonth
            : date.Month >= startMonth || date.Month <= endMonth;
    }

    public static DateOnly Weeks1To5DebtDeadline(
        DateOnly date, IEnumerable<RuleValue> rules)
    {
        var startMonth = GetValue(rules,
            HolidayRuleKeys.Weeks1To5EarningStartMonth, date, 9);

        return EarningYearStart(date, startMonth)
            .AddMonths(12).AddDays(-1);
    }

    public static DateOnly NextMonthEnd(
        DateOnly date, int month)
    {
        var deadline = new DateOnly(date.Year, month,
            DateTime.DaysInMonth(date.Year, month));

        if (date > deadline)
        {
            deadline = new DateOnly(date.Year + 1, month,
                DateTime.DaysInMonth(date.Year + 1, month));
        }

        return deadline;
    }
}