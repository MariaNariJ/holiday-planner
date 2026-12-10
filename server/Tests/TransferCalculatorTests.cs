using Core;

namespace Tests;

// #173: an approved transfer moves holiday into a pot that expires one holiday year later.
public class TransferCalculatorTests
{
    private static readonly List<RuleValue> Rules =
    [
        new(HolidayRuleKeys.Weeks1To5DaysPerMonth, 2.08m, new DateOnly(2020, 9, 1)),
        new(HolidayRuleKeys.Week6HoursPerMonth, 3.083m, new DateOnly(2020, 9, 1))
    ];

    // Mon–Thu 7.5 h, Fri 7 h = 37 h, so one day is 7.4 h
    private static readonly ScheduleHours FullTime =
        new([new SchedulePeriod(new DateOnly(2020, 1, 1), 7.5m, 7.5m, 7.5m, 7.5m, 7m)]);

    private static readonly DateOnly StartSep2026 = new(2026, 9, 1);
    private static readonly DateOnly EndOf2027 = new(2027, 12, 31);
    private static readonly HashSet<DateOnly> NoPublicHolidays = [];

    private static Balance Calc(DateOnly date, params TransferredHoliday[] transfers) =>
        BalanceCalculator.Calculate(date, StartSep2026, FullTime, Rules, [], NoPublicHolidays, transfers);

    // Holiday from Sep 2026 – Aug 2027 that would expire on 31 Dec 2027
    private static TransferredHoliday Weeks1To5(decimal hours) =>
        new(BalanceCalculator.Weeks1To5Account, EndOf2027, hours);

    private static decimal R(decimal value) => Math.Round(value, 2);

    [Fact]
    public void Without_a_transfer_the_old_holiday_expires()
    {
        // On 15 Jan 2028 only Sep–Dec 2027 count: 4 × 2.08 = 8.32 days
        Assert.Equal(8.32m, R(Calc(new DateOnly(2028, 1, 15)).Weeks1To5.AvailableDays));
    }

    [Fact]
    public void Transferred_holiday_is_still_there_after_the_old_deadline()
    {
        // 8.32 days earned since Sep 2027 + 5 transferred days
        var balance = Calc(new DateOnly(2028, 1, 15), Weeks1To5(37m)).Weeks1To5;

        Assert.Equal(13.32m, R(balance.AvailableDays));
        Assert.Equal(new DateOnly(2028, 12, 31), balance.NextExpiry);
    }

    [Fact]
    public void Transferred_holiday_cannot_be_used_before_the_old_deadline()
    {
        // On 31 Dec 2027: 16 months × 2.08 = 33.28 days, minus the 5 days moved to next year
        Assert.Equal(28.28m, R(Calc(EndOf2027, Weeks1To5(37m)).Weeks1To5.AvailableDays));
    }

    [Fact]
    public void Transferred_holiday_expires_one_holiday_year_later()
    {
        // On 15 Jan 2029 the transferred days have expired too: only Sep–Dec 2028 count
        Assert.Equal(8.32m, R(Calc(new DateOnly(2029, 1, 15), Weeks1To5(37m)).Weeks1To5.AvailableDays));
    }

    [Fact]
    public void Holiday_taken_before_the_deadline_does_not_use_the_transferred_days()
    {
        // A week in November 2027 is taken from the old holiday, the 5 transferred days stay
        var november = new BookedHoliday(new DateOnly(2027, 11, 1), new DateOnly(2027, 11, 5),
            BalanceCalculator.Weeks1To5Account, IsPending: false);

        var balance = BalanceCalculator.Calculate(new DateOnly(2028, 1, 15), StartSep2026, FullTime, Rules,
            [november], NoPublicHolidays, [Weeks1To5(37m)]).Weeks1To5;

        Assert.Equal(13.32m, R(balance.AvailableDays));
    }

    [Fact]
    public void A_transfer_never_moves_more_than_the_old_holiday_holds()
    {
        // Only 12 × 2.08 = 24.96 days expire on 31 Dec 2027, so at most that is moved
        var balance = Calc(new DateOnly(2028, 1, 15), Weeks1To5(1000m)).Weeks1To5;

        Assert.Equal(33.28m, R(balance.AvailableDays)); // 8.32 + 24.96
    }

    [Fact]
    public void Week_6_can_be_transferred_too()
    {
        // Week 6 earned in 2026 expires on 30 Apr 2028. One day (7.4 h) of it is moved.
        var startJan2026 = new DateOnly(2026, 1, 1);
        var transfer = new TransferredHoliday(BalanceCalculator.Week6Account, new DateOnly(2028, 4, 30), 7.4m);

        var balance = BalanceCalculator.Calculate(new DateOnly(2028, 5, 1), startJan2026, FullTime, Rules,
            [], NoPublicHolidays, [transfer]).Week6;

        // 37 h earned in 2027 (usable from 1 May 2028) + 7.4 h transferred
        Assert.Equal(44.40m, R(balance.AvailableHours));
    }

    [Fact]
    public void The_ledger_shows_the_transfer_and_expires_less()
    {
        var rows = HolidayLedger.Calculate(new DateOnly(2028, 1, 31), StartSep2026, FullTime, Rules,
            [], NoPublicHolidays, [Weeks1To5(37m)]).Weeks1To5;

        var december = rows.Single(r => r.Month == new DateOnly(2027, 12, 1));

        Assert.Equal(37m, R(december.Transferred));
        Assert.Equal(147.70m, R(december.Expired));  // (24.96 − 5) days × 7.4
        Assert.Equal(98.57m, R(december.Balance));   // (33.28 − 19.96) days × 7.4
    }
    
    private static decimal LeftOnEndOf2027(IEnumerable<BookedHoliday> bookings, params TransferredHoliday[] transfers) =>
        BalanceCalculator.LeftExpiringOn(EndOf2027, BalanceCalculator.Weeks1To5Account, StartSep2026, FullTime,
            Rules, bookings, NoPublicHolidays, transfers);

    [Fact]
    public void Everything_from_the_old_holiday_year_can_be_transferred_when_nothing_is_used()
    {
        // 12 × 2.08 = 24.96 days expire on 31 Dec 2027 = 184.70 h
        Assert.Equal(184.70m, R(LeftOnEndOf2027([])));
    }

    [Fact]
    public void Holiday_already_taken_cannot_also_be_transferred()
    {
        var november = new BookedHoliday(new DateOnly(2027, 11, 1), new DateOnly(2027, 11, 5),
            BalanceCalculator.Weeks1To5Account, IsPending: false);

        // 24.96 − 5 = 19.96 days
        Assert.Equal(147.70m, R(LeftOnEndOf2027([november])));
    }

    [Fact]
    public void Holiday_already_transferred_cannot_be_transferred_again()
    {
        // A first transfer of 5 days leaves 19.96 days
        Assert.Equal(147.70m, R(LeftOnEndOf2027([], Weeks1To5(37m))));
    }
}