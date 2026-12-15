namespace Core;

// The names of the rules, so nobody mistypes them
public static class HolidayRuleKeys
{
    public const string Weeks1To5DaysPerMonth = "weeks_1_5_days_per_month";
    public const string Week6HoursPerMonth = "week_6_hours_per_month";
    public const string FullTimeWeeklyHours = "full_time_weekly_hours";
    public const string MainHolidayDays = "main_holiday_days";
    public const string NoticeMonthsMainHoliday = "notice_months_main_holiday";
    public const string NoticeMonthsOtherHoliday = "notice_months_other_holiday";
    public const string MaxDebtDays = "max_debt_days";
    public const string MaxTransferDays = "max_transfer_days";
    public const string Weeks1To5EarningStartMonth = "weeks_1_5_earning_start_month";
    public const string Weeks1To5UsageMonths = "weeks_1_5_usage_months";

    public const string Week6EarningStartMonth = "week_6_earning_start_month";
    public const string Week6UsageDelayMonths = "week_6_usage_delay_months";
    public const string Week6UsageMonths = "week_6_usage_months";

    public const string MainHolidayStartMonth = "main_holiday_start_month";
    public const string MainHolidayEndMonth = "main_holiday_end_month";

    public const string Weeks1To5TransferDeadlineMonth = "weeks_1_5_transfer_deadline_month";
    public const string Week6TransferDeadlineMonth = "week_6_transfer_deadline_month";


    public static readonly string[] All =
    [
        Weeks1To5DaysPerMonth, Week6HoursPerMonth,
        FullTimeWeeklyHours, MainHolidayDays,
        NoticeMonthsMainHoliday, NoticeMonthsOtherHoliday,
        MaxDebtDays, MaxTransferDays,
        Weeks1To5EarningStartMonth, Weeks1To5UsageMonths,
        Week6EarningStartMonth, Week6UsageDelayMonths,
        Week6UsageMonths,
        MainHolidayStartMonth, MainHolidayEndMonth,
        Weeks1To5TransferDeadlineMonth, Week6TransferDeadlineMonth,
    ];
}

// One value of a rule, valid from a date until the next value starts
public record RuleValue(string Key, decimal Value, DateOnly ValidFrom);

public static class HolidayRuleLookup
{
    // The value that applies on a date: the newest one that has started. Null if none has started yet.
    public static decimal? ValueOn(IEnumerable<RuleValue> values, string key, DateOnly date) =>
        values
            .Where(v => v.Key == key && v.ValidFrom <= date)
            .OrderByDescending(v => v.ValidFrom)
            .Select(v => (decimal?)v.Value)
            .FirstOrDefault();
}