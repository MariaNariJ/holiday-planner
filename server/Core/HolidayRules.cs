namespace Core;

// The balance numbers the rules need, in days, as if the new request already existed.
public record BalanceCheck(decimal AvailableDaysOnStart, decimal Weeks1To5DaysOn31August, decimal MaxDebtDays);

public static class HolidayRules
{
    public const string Weeks1To5 = "weeks_1_5";
    public const string Week6 = "week_6";

    // Returns a list of broken rules. An empty list means the request is valid.
    public static List<string> Validate(
        string account, DateOnly from, DateOnly to,
        int workingDays, BalanceCheck balance, DateOnly today)
    {
        var errors = new List<string>();

        if (from < today)
            errors.Add("You can't request days in the past.");

        if (account == Weeks1To5)
        {
            // A main holiday is 15+ working days starting between May and September.
            var isMainHoliday = workingDays >= 15 && from.Month is >= 5 and <= 9;
            var noticeMonths = isMainHoliday ? 3 : 1;

            if (from < today.AddMonths(noticeMonths))
                errors.Add($"Needs {noticeMonths} month(s) notice.");
        }

        if (account == Week6)
        {
            // The 6th week must be taken on or before the next 30 April.
            var deadline = new DateOnly(from.Year, 4, 30);
            if (from > deadline) deadline = deadline.AddYears(1);

            if (to > deadline)
                errors.Add($"The 6th week must end on or before {deadline:d MMMM yyyy}.");
        }

        // Compared at 2 decimals, so 4.9999… days counts as 5.
        var available = Math.Round(balance.AvailableDaysOnStart, 2);

        if (account == Weeks1To5)
        {
            if (available < -balance.MaxDebtDays)
                errors.Add($"You can go at most {balance.MaxDebtDays:0.##} days into holiday debt.");

            if (Math.Round(balance.Weeks1To5DaysOn31August, 2) < 0)
                errors.Add("Your weeks 1–5 holiday can't be negative on 31 August.");
        }

        if (account == Week6 && available < 0)
            errors.Add("Not enough 6th week holiday left.");

        return errors;
    }
}