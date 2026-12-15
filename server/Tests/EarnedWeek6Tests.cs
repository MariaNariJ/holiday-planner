using Core;

namespace Tests;

public class EarnedWeek6Tests
{
    private static readonly List<RuleValue> Rules =
        [new(HolidayRuleKeys.Week6HoursPerMonth, 3.083m, new DateOnly(2020, 1, 1))];

    // Mon–Thu 7.5 h, Fri 7 h = 37 h
    private static readonly SchedulePeriod FullTime = new(new DateOnly(2020, 1, 1), 7.5m, 7.5m, 7.5m, 7.5m, 7m);

    // 5 × 3.7 h = 18.5 h, half time
    private static readonly SchedulePeriod HalfTime = new(new DateOnly(2020, 1, 1), 3.7m, 3.7m, 3.7m, 3.7m, 3.7m);

    private static ScheduleHours Schedule(params SchedulePeriod[] periods) => new(periods);

    [Fact]
    public void A_full_month_full_time_earns_3_083_hours()
    {
        var result = EarnedWeek6.Earned(new DateOnly(2026, 1, 1), new DateOnly(2026, 1, 31), Schedule(FullTime), Rules);

        Assert.Equal(3.083m, Assert.Single(result).Hours);
    }

    [Fact]
    public void A_month_that_is_not_finished_earns_nothing_yet()
    {
        var result = EarnedWeek6.Earned(new DateOnly(2026, 1, 1), new DateOnly(2026, 1, 30), Schedule(FullTime), Rules);

        Assert.Empty(result);
    }

    [Fact]
    public void Starting_mid_month_earns_a_share_of_the_month()
    {
        // 16–30 November = 15 of 30 days
        var result = EarnedWeek6.Earned(new DateOnly(2026, 11, 16), new DateOnly(2026, 11, 30), Schedule(FullTime), Rules);

        Assert.Equal(1.5415m, Assert.Single(result).Hours);
    }

    [Fact]
    public void Half_time_earns_half_the_hours()
    {
        // 3.083 × 18.5 / 37
        var result = EarnedWeek6.Earned(new DateOnly(2026, 1, 1), new DateOnly(2026, 1, 31), Schedule(HalfTime), Rules);

        Assert.Equal(1.5415m, Assert.Single(result).Hours);
    }

    // Case: hours earned in 2026 can be used 1 May 2027 – 30 Apr 2028
    [Fact]
    public void A_whole_calendar_year_gives_12_months_usable_from_May_until_April()
    {
        var result = EarnedWeek6.Earned(new DateOnly(2026, 1, 1), new DateOnly(2026, 12, 31), Schedule(FullTime), Rules);

        Assert.Equal(12, result.Count);
        Assert.Equal(36.996m, result.Sum(m => m.Hours));
        Assert.All(result, m => Assert.Equal(new DateOnly(2027, 5, 1), m.UsableFrom));
        Assert.All(result, m => Assert.Equal(new DateOnly(2028, 4, 30), m.ExpiresOn));
    }

    [Fact]
    public void January_starts_a_new_earning_year()
    {
        Assert.Equal(new DateOnly(2028, 4, 30),
            HolidayPeriods.Week6ExpiresOn(new DateOnly(2026, 12, 1), []));

        Assert.Equal(new DateOnly(2029, 4, 30),
            HolidayPeriods.Week6ExpiresOn(new DateOnly(2027, 1, 1), []));
    }

    [Fact]
    public void A_rule_change_only_affects_months_after_it()
    {
        var rules = new List<RuleValue>(Rules)
            { new(HolidayRuleKeys.Week6HoursPerMonth, 3.5m, new DateOnly(2027, 1, 1)) };

        var result = EarnedWeek6.Earned(new DateOnly(2026, 12, 1), new DateOnly(2027, 1, 31), Schedule(FullTime), rules);

        Assert.Equal(3.083m, result[0].Hours); // December
        Assert.Equal(3.5m, result[1].Hours);   // January
    }

    [Fact]
    public void A_schedule_change_only_changes_the_hours_from_that_month()
    {
        var halfTimeFrom2027 = HalfTime with { ValidFrom = new DateOnly(2027, 1, 1) };

        var result = EarnedWeek6.Earned(new DateOnly(2026, 12, 1), new DateOnly(2027, 1, 31), Schedule(FullTime, halfTimeFrom2027), Rules);

        Assert.Equal(3.083m, result[0].Hours);  // December, 37 h
        Assert.Equal(1.5415m, result[1].Hours); // January, 18.5 h
    }

    [Fact]
    public void Without_a_rule_it_throws_instead_of_giving_zero()
    {
        Assert.Throws<InvalidOperationException>(() =>
            EarnedWeek6.Earned(new DateOnly(2026, 1, 1), new DateOnly(2026, 1, 31), Schedule(FullTime), []));
    }

    // Days are the same, hours follow the schedule
    [Fact]
    public void Full_time_and_half_time_earn_the_same_days()
    {
        var full = EarnedWeek6.Earned(new DateOnly(2026, 1, 1), new DateOnly(2026, 1, 31), Schedule(FullTime), Rules);
        var half = EarnedWeek6.Earned(new DateOnly(2026, 1, 1), new DateOnly(2026, 1, 31), Schedule(HalfTime), Rules);

        Assert.Equal(0.4166m, Math.Round(full[0].Days, 4));
        Assert.Equal(full[0].Days, half[0].Days);
    }
    [Fact]
    public void Full_time_hours_change_only_affects_later_months()
    {
        var rules = new List<RuleValue>(Rules)
        {
            new(HolidayRuleKeys.FullTimeWeeklyHours, 37m,
                new DateOnly(2020, 1, 1)),
            new(HolidayRuleKeys.FullTimeWeeklyHours, 40m,
                new DateOnly(2027, 1, 1))
        };

        var result = EarnedWeek6.Earned(
            new DateOnly(2026, 12, 1),
            new DateOnly(2027, 1, 31),
            Schedule(FullTime), rules);

        Assert.Equal(3.083m, result[0].Hours);
        Assert.Equal(3.083m * 37m / 40m, result[1].Hours);
    }[Fact]
    public void A_40_hour_schedule_earns_full_rate_under_40_hour_rule()
    {
    var rules = new List<RuleValue>(Rules)
    {
        new(HolidayRuleKeys.FullTimeWeeklyHours, 40m,
            new DateOnly(2027, 1, 1))
    };

    var schedule = new SchedulePeriod(
        new DateOnly(2027, 1, 1), 8m, 8m, 8m, 8m, 8m);

    var result = EarnedWeek6.Earned(
        new DateOnly(2027, 1, 1),
        new DateOnly(2027, 1, 31),
        Schedule(schedule), rules);

    Assert.Equal(3.083m, Assert.Single(result).Hours);
    Assert.Equal(3.083m / 8m, result[0].Days);
    }

}