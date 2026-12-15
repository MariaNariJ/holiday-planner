namespace Core;

// The balance numbers the rules need, in days, as if the new request already existed.
public record BalanceCheck(
    decimal AvailableDaysOnStart,
    decimal Weeks1To5DaysOnDeadline,
    decimal MaxDebtDays,
    DateOnly? DebtDeadline = null,
    DateOnly? Week6Deadline = null);
public record HolidayValidationRules(
    int MainHolidayDays,
    int NoticeMonthsMainHoliday,
    int NoticeMonthsOtherHoliday,
    int MainHolidayStartMonth = 5,
    int MainHolidayEndMonth = 9);

public static class HolidayRules
{
    public const string Weeks1To5 = "weeks_1_5";
    public const string Week6 = "week_6";

    // Returns a list of broken rules. An empty list means the request is valid.
    public static List<string> Validate(
        string account, DateOnly from, DateOnly to,
        int workingDays, BalanceCheck balance, DateOnly today,
        HolidayValidationRules rules)
    {
        var errors = new List<string>();

        if (from < today)
            errors.Add("You can't request days in the past.");

        if (account == Weeks1To5)
        {
            var isMainHoliday = workingDays >= rules.MainHolidayDays
                                && HolidayPeriods.IsMainHolidayMonth(
                                    from,
                                    rules.MainHolidayStartMonth,
                                    rules.MainHolidayEndMonth);

            var noticeMonths = isMainHoliday
                ? rules.NoticeMonthsMainHoliday
                : rules.NoticeMonthsOtherHoliday;

            if (from < today.AddMonths(noticeMonths))
                errors.Add($"Needs {noticeMonths} month(s) notice.");
        }

        if (account == Week6)
        {

            var deadline = balance.Week6Deadline
                           ?? HolidayPeriods.NextMonthEnd(from, 4);

            if (to > deadline)
                errors.Add($"The 6th week must end on or before {deadline:d MMMM yyyy}.");
        }

        // Compared at 2 decimals, so 4.9999… days counts as 5.
        var available = Math.Round(balance.AvailableDaysOnStart, 2);

        if (account == Weeks1To5)
        {
            if (available < -balance.MaxDebtDays)
                errors.Add($"You can go at most {balance.MaxDebtDays:0.##} days into holiday debt.");

            if (Math.Round(balance.Weeks1To5DaysOnDeadline, 2) < 0)
            {
                var deadline = balance.DebtDeadline?.ToString("d MMMM")
                               ?? "31 August";

                errors.Add($"Your weeks 1–5 holiday can't be negative on {deadline}.");
            }
        }

        if (account == Week6 && available < 0)
            errors.Add("Not enough 6th week holiday left.");

        return errors;
    }
}