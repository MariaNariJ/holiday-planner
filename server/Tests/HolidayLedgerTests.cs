using Core;

namespace Tests;

public class HolidayLedgerTests
{
    private static readonly List<RuleValue> Rules =
    [
        new(HolidayRuleKeys.Weeks1To5DaysPerMonth, 2.08m, new DateOnly(2020, 9, 1)),
        new(HolidayRuleKeys.Week6HoursPerMonth, 3.083m, new DateOnly(2020, 9, 1))
    ];

    // Mon–Thu 7.5 h, Fri 7 h = 37 h
    private static readonly SchedulePeriod FullTime = new(new DateOnly(2020, 1, 1), 7.5m, 7.5m, 7.5m, 7.5m, 7m);
    private static readonly DateOnly StartSep2026 = new(2026, 9, 1);

    private static Ledger Calc(DateOnly upTo, params BookedHoliday[] bookings) =>
        HolidayLedger.Calculate(upTo, StartSep2026, new ScheduleHours([FullTime]), Rules, bookings, new HashSet<DateOnly>());

    private static BookedHoliday Week(DateOnly monday, bool pending = false) =>
        new(monday, monday.AddDays(4), BalanceCalculator.Weeks1To5Account, pending);

    private static decimal R(decimal value) => Math.Round(value, 2);

    [Fact]
    public void Each_month_earns_15_39_hours_and_the_balance_adds_up()
    {
        var rows = Calc(new DateOnly(2026, 11, 30)).Weeks1To5;

        Assert.Equal(3, rows.Count); // Sep, Oct, Nov
        Assert.All(rows, r => Assert.Equal(15.39m, R(r.Earned)));
        Assert.Equal(46.18m, R(rows[2].Balance));
    }

    [Fact]
    public void An_approved_week_is_used_in_its_month()
    {
        var rows = Calc(new DateOnly(2026, 11, 30), Week(new DateOnly(2026, 10, 5))).Weeks1To5;

        Assert.Equal(37m, R(rows[1].Used));       // October
        Assert.Equal(-6.22m, R(rows[1].Balance)); // 2 × 15.39 − 37
        Assert.Equal(9.18m, R(rows[2].Balance));  // November earns it back
    }

    [Fact]
    public void Pending_holiday_is_not_in_the_ledger()
    {
        var rows = Calc(new DateOnly(2026, 11, 30), Week(new DateOnly(2026, 10, 5), pending: true)).Weeks1To5;

        Assert.All(rows, r => Assert.Equal(0m, R(r.Used)));
    }

    [Fact]
    public void Unused_holiday_expires_on_31_december()
    {
        var rows = Calc(new DateOnly(2028, 1, 31)).Weeks1To5;
        var december2027 = rows.Single(r => r.Month == new DateOnly(2027, 12, 1));

        // The whole earning year Sep 2026 – Aug 2027 (24.96 days) expires
        Assert.Equal(184.70m, R(december2027.Expired));
        Assert.Equal(61.57m, R(december2027.Balance)); // only Sep–Dec 2027 is left
    }

    [Fact]
    public void Old_holiday_is_used_first_so_less_expires()
    {
        var rows = Calc(new DateOnly(2028, 1, 31), Week(new DateOnly(2027, 11, 1))).Weeks1To5;
        var december2027 = rows.Single(r => r.Month == new DateOnly(2027, 12, 1));

        Assert.Equal(147.70m, R(december2027.Expired)); // 24.96 − 5 days
        Assert.Equal(61.57m, R(december2027.Balance));  // same as the balance calculator
    }

    [Fact]
    public void Week_6_has_its_own_ledger()
    {
        var rows = Calc(new DateOnly(2026, 11, 30)).Week6;

        Assert.Equal(3, rows.Count);
        Assert.All(rows, r => Assert.Equal(3.08m, R(r.Earned)));
        Assert.Equal(9.25m, R(rows[2].Balance));
    }

    [Fact]
    public void Transferred_is_always_0_until_transfers_are_built()
    {
        var rows = Calc(new DateOnly(2026, 11, 30), Week(new DateOnly(2026, 10, 5))).Weeks1To5;

        Assert.All(rows, r => Assert.Equal(0m, r.Transferred));
    }

    [Fact]
    public void A_holiday_that_continues_after_the_date_only_counts_up_to_the_date()
    {
        // Holiday 5–9 October, ledger up to Wednesday 7 October: Mon–Wed = 22.5 h
        var rows = Calc(new DateOnly(2026, 10, 7), Week(new DateOnly(2026, 10, 5))).Weeks1To5;

        Assert.Equal(2, rows.Count);              // Sep, and October so far
        Assert.Equal(22.5m, R(rows[1].Used));
        Assert.Equal(-7.11m, R(rows[1].Balance)); // 15.39 − 22.5
    }
}