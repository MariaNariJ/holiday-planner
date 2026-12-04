namespace Core;

// A holiday request as the balance needs it.
public record BookedHoliday(
    DateOnly From, DateOnly To, string Account, bool IsPending,
    TimeOnly? FromTime = null, TimeOnly? ToTime = null);

// One account on one date. Hours use the day length on that date.
public record AccountBalance(
    decimal EarnedHours,
    decimal UsedHours,
    decimal PendingHours,
    decimal AvailableHours,
    decimal AvailableDays,
    DateOnly? NextExpiry);

public record Balance(AccountBalance Weeks1To5, AccountBalance Week6);

public static class BalanceCalculator
{
    public const string Weeks1To5Account = "weeks_1_5";
    public const string Week6Account = "week_6";

    public static Balance Calculate(
        DateOnly date,
        DateOnly employmentStart,
        ScheduleHours schedule,
        IEnumerable<RuleValue> rules,
        IEnumerable<BookedHoliday> bookings,
        ISet<DateOnly> publicHolidays)
    {
        var ruleList = rules.ToList();
        var bookingList = bookings.ToList();
        
        DateOnly CountFrom(string key) => FirstCountedDay(ruleList, key, employmentStart);

        return new Balance(
            ForAccount(date,
                EarnedWeeks1To5.Earned(CountFrom(HolidayRuleKeys.Weeks1To5DaysPerMonth), date, schedule, ruleList),
                bookingList.Where(b => b.Account == Weeks1To5Account), schedule, publicHolidays),
            ForAccount(date,
                EarnedWeek6.Earned(CountFrom(HolidayRuleKeys.Week6HoursPerMonth), date, schedule, ruleList),
                bookingList.Where(b => b.Account == Week6Account), schedule, publicHolidays));
    }
    // Holiday is only counted from the first rule (the holiday law from 1 Sep 2020).
    // Older months earn nothing here; that holiday expired long ago.
    
    internal static DateOnly FirstCountedDay(List<RuleValue> rules, string key, DateOnly employmentStart)
    {
        var firstRule = rules.Where(r => r.Key == key).Select(r => (DateOnly?)r.ValidFrom).Min();
        return firstRule is { } first && first > employmentStart ? first : employmentStart;
    }

    // Holiday earned in one month, and how much of it has been taken.
    internal class Pot(EarnedMonth earned)
    {
        public EarnedMonth Earned { get; } = earned;
        public decimal Used { get; set; }
        public decimal Pending { get; set; }
        public decimal Left => Earned.Days - Used - Pending;
    }
    
    // Each holiday day takes from the pot that expires first. What no pot can cover is debt.
    internal static (List<Pot> Pots, decimal DebtUsed, decimal DebtPending) Allocate(
        List<EarnedMonth> earned,
        IEnumerable<BookedHoliday> bookings,
        ScheduleHours schedule,
        ISet<DateOnly> publicHolidays)
    {
        // The pot that expires first is used first.
        var pots = earned.Select(m => new Pot(m)).OrderBy(p => p.Earned.ExpiresOn).ThenBy(p => p.Earned.Month).ToList();
        decimal debtUsed = 0, debtPending = 0;

        foreach (var (day, days, isPending) in HolidayDays(bookings, schedule, publicHolidays).OrderBy(d => d.Day))
        {
            var left = days;

            // First holiday that can be used on that day, then holiday earned later (pays back debt).
            var candidates = pots.Where(p => p.Earned.UsableFrom <= day && p.Earned.ExpiresOn >= day)
                .Concat(pots.Where(p => p.Earned.UsableFrom > day));

            foreach (var pot in candidates)
            {
                if (left == 0) break;
                var take = Math.Min(left, pot.Left);
                if (take <= 0) continue;
                if (isPending) pot.Pending += take; else pot.Used += take;
                left -= take;
            }

            if (isPending) debtPending += left; else debtUsed += left;
        }

        return (pots, debtUsed, debtPending);
    }
    
    private static AccountBalance ForAccount(
        DateOnly date,
        List<EarnedMonth> earned,
        IEnumerable<BookedHoliday> bookings,
        ScheduleHours schedule,
        ISet<DateOnly> publicHolidays)
    {
        var (pots, debtUsed, debtPending) = Allocate(earned, bookings, schedule, publicHolidays);

        // Only holiday that is usable and not expired on the date counts.
        var valid = pots.Where(p => p.Earned.UsableFrom <= date && p.Earned.ExpiresOn >= date).ToList();
        var earnedDays = valid.Sum(p => p.Earned.Days);
        var usedDays = valid.Sum(p => p.Used) + debtUsed;
        var pendingDays = valid.Sum(p => p.Pending) + debtPending;
        var availableDays = earnedDays - usedDays - pendingDays;

        var dayLength = schedule.WeeklyHours(date) / 5;
        var nextExpiry = valid.Where(p => p.Left > 0).Select(p => (DateOnly?)p.Earned.ExpiresOn).Min();

        return new AccountBalance(
            earnedDays * dayLength,
            usedDays * dayLength,
            pendingDays * dayLength,
            availableDays * dayLength,
            availableDays,
            nextExpiry);
    }

    // Each working day of each booking, in days: its hours divided by the day length then.
    // Same skipping rules as HolidayCalculator: days off and public holidays cost nothing.
    internal static IEnumerable<(DateOnly Day, decimal Days, bool IsPending)> HolidayDays(
        IEnumerable<BookedHoliday> bookings, ScheduleHours schedule, ISet<DateOnly> publicHolidays)
    {
        foreach (var booking in bookings)
        {
            for (var day = booking.From; day <= booking.To; day = day.AddDays(1))
            {
                var hours = schedule.HoursOn(day);
                if (hours == 0 || publicHolidays.Contains(day))
                    continue;
                
                // A part day costs only the hours between its times.
                if (booking.FromTime is { } start && booking.ToTime is { } end)
                    hours = PartDayCalculator.HoursBetween(start, end);
                
                yield return (day, hours / (schedule.WeeklyHours(day) / 5), booking.IsPending);
            }
        }
    }
}