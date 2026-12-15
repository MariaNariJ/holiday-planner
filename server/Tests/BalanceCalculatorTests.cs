using Core;

namespace Tests;

public class BalanceCalculatorTests
{
    private static readonly List<RuleValue> Rules =
    [
        new(HolidayRuleKeys.Weeks1To5DaysPerMonth, 2.08m, new DateOnly(2020, 9, 1)),
        new(HolidayRuleKeys.Week6HoursPerMonth, 3.083m, new DateOnly(2020, 9, 1))
    ];

    // Mon–Thu 7.5 h, Fri 7 h = 37 h
    private static readonly SchedulePeriod FullTime = new(new DateOnly(2020, 1, 1), 7.5m, 7.5m, 7.5m, 7.5m, 7m);

    private static readonly DateOnly StartSep2026 = new(2026, 9, 1);
    private static readonly HashSet<DateOnly> NoPublicHolidays = [];

    private static Balance Calc(DateOnly date, params BookedHoliday[] bookings) =>
        BalanceCalculator.Calculate(date, StartSep2026, new ScheduleHours([FullTime]), Rules, bookings, NoPublicHolidays);

    private static BookedHoliday Week(DateOnly monday, bool pending = false) =>
        new(monday, monday.AddDays(4), BalanceCalculator.Weeks1To5Account, pending);

    // Only the API rounds, so the tests round the same way.
    private static decimal R(decimal value) => Math.Round(value, 2);

    [Fact]
    public void After_one_month_full_time_has_2_08_days_and_15_39_hours()
    {
        var balance = Calc(new DateOnly(2026, 9, 30)).Weeks1To5;

        Assert.Equal(2.08m, R(balance.AvailableDays));
        Assert.Equal(15.39m, R(balance.AvailableHours));
    }
    
    [Fact]
    public void A_part_day_is_counted_by_its_times_not_as_a_full_day()
    {
        // Monday 08:00-12:00 is 4 h, and one day is 37 / 5 = 7.4 h.
        var partDay = new BookedHoliday(
            new DateOnly(2026, 9, 7), new DateOnly(2026, 9, 7),
            BalanceCalculator.Weeks1To5Account, false,
            new TimeOnly(8, 0), new TimeOnly(12, 0));

        var balance = Calc(new DateOnly(2026, 9, 30), partDay).Weeks1To5;

        Assert.Equal(R(2.08m - 4m / 7.4m), R(balance.AvailableDays));
    }

    [Fact]
    public void A_booking_without_times_still_costs_the_whole_day()
    {
        var fullDay = new BookedHoliday(
            new DateOnly(2026, 9, 7), new DateOnly(2026, 9, 7),
            BalanceCalculator.Weeks1To5Account, false);

        var balance = Calc(new DateOnly(2026, 9, 30), fullDay).Weeks1To5;

        // A full Monday is 7.5 h, and one day is 7.4 h.
        Assert.Equal(R(2.08m - 7.5m / 7.4m), R(balance.AvailableDays));
    }

    [Fact]
    public void An_approved_week_is_used_and_lowers_what_is_available()
    {
        // Sep 2026 – Jun 2027 = 10 months = 20.8 days. One week = 5 days = 37 h.
        var balance = Calc(new DateOnly(2027, 6, 30), Week(new DateOnly(2027, 2, 1))).Weeks1To5;

        Assert.Equal(153.92m, R(balance.EarnedHours));
        Assert.Equal(37m, R(balance.UsedHours));
        Assert.Equal(0m, R(balance.PendingHours));
        Assert.Equal(116.92m, R(balance.AvailableHours));
    }

    [Fact]
    public void A_pending_week_is_shown_as_pending_not_used()
    {
        var balance = Calc(new DateOnly(2027, 6, 30), Week(new DateOnly(2027, 2, 1), pending: true)).Weeks1To5;

        Assert.Equal(0m, R(balance.UsedHours));
        Assert.Equal(37m, R(balance.PendingHours));
        Assert.Equal(116.92m, R(balance.AvailableHours));
    }

    [Fact]
    public void A_public_holiday_inside_a_request_costs_nothing()
    {
        var wednesday = new DateOnly(2027, 2, 3);
        var balance = BalanceCalculator.Calculate(new DateOnly(2027, 6, 30), StartSep2026,
            new ScheduleHours([FullTime]), Rules, [Week(new DateOnly(2027, 2, 1))], new HashSet<DateOnly> { wednesday }).Weeks1To5;

        Assert.Equal(29.5m, R(balance.UsedHours)); // 37 − 7.5
    }

    [Fact]
    public void Holiday_from_an_old_earning_year_expires_on_31_december()
    {
        // On 15 Jan 2028 only Sep–Dec 2027 count: 4 × 2.08 = 8.32 days
        var balance = Calc(new DateOnly(2028, 1, 15)).Weeks1To5;

        Assert.Equal(8.32m, R(balance.AvailableDays));
        Assert.Equal(new DateOnly(2028, 12, 31), balance.NextExpiry);
    }

    [Fact]
    public void Old_holiday_is_used_first_before_it_expires()
    {
        // The November 2027 week is taken from the 2026–27 holiday, so the new holiday is untouched.
        var balance = Calc(new DateOnly(2028, 1, 15), Week(new DateOnly(2027, 11, 1))).Weeks1To5;

        Assert.Equal(8.32m, R(balance.AvailableDays));
    }

    [Fact]
    public void Taking_more_than_earned_gives_debt()
    {
        // Two weeks in October, only one month earned: 2.08 − 10 = −7.92 days
        var balance = Calc(new DateOnly(2026, 9, 30),
            Week(new DateOnly(2026, 10, 5)), Week(new DateOnly(2026, 10, 12))).Weeks1To5;

        Assert.Equal(-7.92m, R(balance.AvailableDays));
        Assert.Equal(-58.61m, R(balance.AvailableHours));
    }

    [Fact]
    public void A_schedule_change_keeps_the_days_and_recalculates_the_hours()
    {
        // From 2027 no Fridays: 30 h a week, so a day is 6 h instead of 7.4 h
        var partTime = FullTime with { ValidFrom = new DateOnly(2027, 1, 1), Friday = 0m };
        var balance = BalanceCalculator.Calculate(new DateOnly(2027, 1, 31), StartSep2026,
            new ScheduleHours([FullTime, partTime]), Rules, [], NoPublicHolidays).Weeks1To5;

        Assert.Equal(10.4m, R(balance.AvailableDays));   // 5 months × 2.08
        Assert.Equal(62.4m, R(balance.AvailableHours));  // 10.4 × 6
    }

    [Fact]
    public void Week_6_earned_in_2026_can_only_be_used_from_1_may_2027()
    {
        var startJan2026 = new DateOnly(2026, 1, 1);
        Balance On(DateOnly date) => BalanceCalculator.Calculate(date, startJan2026,
            new ScheduleHours([FullTime]), Rules, [], NoPublicHolidays);

        Assert.Equal(0m, R(On(new DateOnly(2027, 4, 30)).Week6.AvailableHours));
        Assert.Equal(37m, R(On(new DateOnly(2027, 5, 1)).Week6.AvailableHours));
    }
    
    [Fact]
    public void Months_before_the_first_rule_earn_nothing_instead_of_failing()
    {
        // Started in January 2020, but the rules start on 1 Sep 2020: only September counts.
        var balance = BalanceCalculator.Calculate(new DateOnly(2020, 9, 30), new DateOnly(2020, 1, 1),
            new ScheduleHours([FullTime]), Rules, [], NoPublicHolidays).Weeks1To5;

        Assert.Equal(2.08m, R(balance.AvailableDays));
    }
    [Fact]
    public void Zero_week6_accrual_produces_zero_balance_and_ledger()
    {
        var start = new DateOnly(2027, 1, 1);
        var date = new DateOnly(2028, 5, 1);
        var rules = new List<RuleValue>(Rules)
        {
            new(HolidayRuleKeys.Week6HoursPerMonth, 0m, start)
        };

        var schedule = new ScheduleHours([FullTime]);

        var balance = BalanceCalculator.Calculate(
            date, start, schedule, rules, [], NoPublicHolidays);

        Assert.Equal(0m, balance.Week6.AvailableHours);
        Assert.Equal(0m, balance.Week6.EarnedHours);
        Assert.Null(balance.Week6.NextExpiry);
        Assert.True(balance.Weeks1To5.AvailableHours > 0);

        var ledger = HolidayLedger.Calculate(
            date, start, schedule, rules, [], NoPublicHolidays);

        Assert.NotEmpty(ledger.Week6);

        Assert.All(ledger.Week6, row =>
        {
            Assert.Equal(0m, row.Earned);
            Assert.Equal(0m, row.Balance);
        });
    }

    [Fact]
    public void Disabling_week6_accrual_preserves_previously_earned_holiday()
    {
        var start = new DateOnly(2026, 1, 1);
        var change = new DateOnly(2027, 1, 1);
        var date = new DateOnly(2027, 5, 1);

        var rules = new List<RuleValue>(Rules)
        {
            new(HolidayRuleKeys.Week6HoursPerMonth, 0m, change)
        };

        var schedule = new ScheduleHours([FullTime]);

        var balance = BalanceCalculator.Calculate(
            date, start, schedule, rules, [], NoPublicHolidays);

        Assert.Equal(37m, R(balance.Week6.AvailableHours));

        var ledger = HolidayLedger.Calculate(
            date, start, schedule, rules, [], NoPublicHolidays);

        Assert.Equal(37m, R(ledger.Week6.Sum(row => row.Earned)));

        Assert.All(ledger.Week6.Where(row => row.Month >= change),
            row => Assert.Equal(0m, row.Earned));
    }
}