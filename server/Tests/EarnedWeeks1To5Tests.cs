using Core;

namespace Tests;

public class EarnedWeeks1To5Tests
{
    private static readonly List<RuleValue> Rules =
        [new(HolidayRuleKeys.Weeks1To5DaysPerMonth, 2.08m, new DateOnly(2020, 9, 1))];

    // Mon–Thu 7.5 h, Fri 7 h = 37 h
    private static readonly SchedulePeriod FullTime = new(new DateOnly(2020, 1, 1), 7.5m, 7.5m, 7.5m, 7.5m, 7m);

    private static ScheduleHours Schedule(params SchedulePeriod[] periods) => new(periods);

    [Fact]
    public void A_full_month_full_time_earns_2_08_days_and_15_392_hours()
    {
        var result = EarnedWeeks1To5.Earned(new DateOnly(2026, 9, 1), new DateOnly(2026, 9, 30), Schedule(FullTime), Rules);

        var month = Assert.Single(result);
        Assert.Equal(2.08m, month.Days);
        Assert.Equal(15.392m, month.Hours);
    }

    [Fact]
    public void A_month_that_is_not_finished_earns_nothing_yet()
    {
        var result = EarnedWeeks1To5.Earned(new DateOnly(2026, 9, 1), new DateOnly(2026, 9, 29), Schedule(FullTime), Rules);

        Assert.Empty(result);
    }

    [Fact]
    public void Starting_mid_month_earns_a_share_of_the_month()
    {
        // 16–30 November = 15 of 30 days
        var result = EarnedWeeks1To5.Earned(new DateOnly(2026, 11, 16), new DateOnly(2026, 11, 30), Schedule(FullTime), Rules);

        Assert.Equal(1.04m, Assert.Single(result).Days);
    }

    [Fact]
    public void Part_time_earns_the_same_days_but_fewer_hours()
    {
        var thirtyHours = FullTime with { Friday = 0m }; // 4 × 7.5 = 30 h

        var result = EarnedWeeks1To5.Earned(new DateOnly(2026, 9, 1), new DateOnly(2026, 9, 30), Schedule(thirtyHours), Rules);

        var month = Assert.Single(result);
        Assert.Equal(2.08m, month.Days);
        Assert.Equal(12.48m, month.Hours);
    }

    [Fact]
    public void A_whole_earning_year_gives_12_months_that_expire_on_31_december_the_year_after()
    {
        var result = EarnedWeeks1To5.Earned(new DateOnly(2026, 9, 1), new DateOnly(2027, 8, 31), Schedule(FullTime), Rules);

        Assert.Equal(12, result.Count);
        Assert.Equal(24.96m, result.Sum(m => m.Days));
        Assert.All(result, m => Assert.Equal(new DateOnly(2027, 12, 31), m.ExpiresOn));
    }

    [Fact]
    public void September_starts_a_new_earning_year()
    {
        Assert.Equal(new DateOnly(2027, 12, 31),
            HolidayPeriods.Weeks1To5ExpiresOn(new DateOnly(2027, 8, 1), []));

        Assert.Equal(new DateOnly(2028, 12, 31),
            HolidayPeriods.Weeks1To5ExpiresOn(new DateOnly(2027, 9, 1), []));
    }

    [Fact]
    public void A_rule_change_only_affects_months_after_it()
    {
        var rules = new List<RuleValue>(Rules)
            { new(HolidayRuleKeys.Weeks1To5DaysPerMonth, 2.5m, new DateOnly(2027, 1, 1)) };

        var result = EarnedWeeks1To5.Earned(new DateOnly(2026, 12, 1), new DateOnly(2027, 1, 31), Schedule(FullTime), rules);

        Assert.Equal(2.08m, result[0].Days); // December
        Assert.Equal(2.5m, result[1].Days);  // January
    }

    [Fact]
    public void A_schedule_change_only_changes_the_hours_from_that_month()
    {
        var partTimeFrom2027 = FullTime with { ValidFrom = new DateOnly(2027, 1, 1), Friday = 0m };

        var result = EarnedWeeks1To5.Earned(new DateOnly(2026, 12, 1), new DateOnly(2027, 1, 31), Schedule(FullTime, partTimeFrom2027), Rules);

        Assert.Equal(15.392m, result[0].Hours); // December, 37 h
        Assert.Equal(12.48m, result[1].Hours);  // January, 30 h
    }

    [Fact]
    public void Without_a_rule_it_throws_instead_of_giving_zero()
    {
        Assert.Throws<InvalidOperationException>(() =>
            EarnedWeeks1To5.Earned(new DateOnly(2026, 9, 1), new DateOnly(2026, 9, 30), Schedule(FullTime), []));
    }
}