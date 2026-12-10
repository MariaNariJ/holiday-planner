namespace Core;

// One month in the ledger, in hours (with the day length at the end of that month).
public record LedgerMonth(DateOnly Month, decimal Earned, decimal Used, decimal Expired, decimal Transferred, decimal Balance);

public record Ledger(List<LedgerMonth> Weeks1To5, List<LedgerMonth> Week6);

public static class HolidayLedger
{
    // One row per month for each account, up to and including upTo (also a future date).
    public static Ledger Calculate(
        DateOnly upTo,
        DateOnly employmentStart,
        ScheduleHours schedule,
        IEnumerable<RuleValue> rules,
        IEnumerable<BookedHoliday> bookings,
        ISet<DateOnly> publicHolidays,
        IEnumerable<TransferredHoliday>? transfers = null)
    {
        var ruleList = rules.ToList();
        var transferList = (transfers ?? []).ToList();

        // Only approved holiday is in the ledger, and only the days up to upTo.
        var taken = bookings
            .Where(b => !b.IsPending && b.From <= upTo)
            .Select(b => b with { To = b.To > upTo ? upTo : b.To })
            .ToList();

        DateOnly CountFrom(string key) => BalanceCalculator.FirstCountedDay(ruleList, key, employmentStart);

        return new Ledger(
            ForAccount(upTo,
                EarnedWeeks1To5.Earned(CountFrom(HolidayRuleKeys.Weeks1To5DaysPerMonth), upTo, schedule, ruleList),
                taken.Where(b => b.Account == BalanceCalculator.Weeks1To5Account).ToList(),
                transferList.Where(t => t.Account == BalanceCalculator.Weeks1To5Account).ToList(),
                schedule, publicHolidays),
            ForAccount(upTo,
                EarnedWeek6.Earned(CountFrom(HolidayRuleKeys.Week6HoursPerMonth), upTo, schedule, ruleList),
                taken.Where(b => b.Account == BalanceCalculator.Week6Account).ToList(),
                transferList.Where(t => t.Account == BalanceCalculator.Week6Account).ToList(),
                schedule, publicHolidays));
    }

    private static List<LedgerMonth> ForAccount(
        DateOnly upTo,
        List<EarnedMonth> earned,
        List<BookedHoliday> taken,
        List<TransferredHoliday> transfers,
        ScheduleHours schedule,
        ISet<DateOnly> publicHolidays)
    {
        // The same pots as the balance, so the two always agree.
        var (pots, _, _) = BalanceCalculator.Allocate(earned, taken, transfers, schedule, publicHolidays);
        var daysTaken = BalanceCalculator.HolidayDays(taken, schedule, publicHolidays).ToList();

        var rows = new List<LedgerMonth>();
        if (earned.Count == 0 && daysTaken.Count == 0) return rows;

        // Start at the first month with something in it.
        var firstMonths = earned.Select(e => e.Month)
            .Concat(daysTaken.Select(d => new DateOnly(d.Day.Year, d.Day.Month, 1)));
        var month = firstMonths.Min();
        var lastMonth = new DateOnly(upTo.Year, upTo.Month, 1);
        decimal balanceDays = 0;

        for (; month <= lastMonth; month = month.AddMonths(1))
        {
            var lastDay = month.AddMonths(1).AddDays(-1);
            var m = month; // the loop variable can't be used in the lambdas below

            var earnedDays = earned.Where(e => e.Month == m).Sum(e => e.Days);
            var usedDays = daysTaken.Where(d => d.Day.Year == m.Year && d.Day.Month == m.Month).Sum(d => d.Days);

            // Pots that expire at the end of this month: what is still left expires,
            // what was transferred moves on to next year instead.
            var expiringNow = lastDay <= upTo
                ? pots.Where(p => p.Earned.ExpiresOn == lastDay).ToList()
                : [];
            var expiredDays = expiringNow.Sum(p => p.Left);
            var transferredDays = expiringNow.Sum(p => p.Transferred);

            // Transferred days stay in the account (in the new pot), so they don't lower the balance.
            balanceDays += earnedDays - usedDays - expiredDays;

            // Days are turned into hours with the day length at the end of the month,
            // so a schedule change keeps the days and only changes the hours.
            var dayLength = schedule.WeeklyHours(lastDay) / 5;

            rows.Add(new LedgerMonth(
                month,
                earnedDays * dayLength,
                usedDays * dayLength,
                expiredDays * dayLength,
                transferredDays * dayLength,
                balanceDays * dayLength));
        }

        return rows;
    }
}