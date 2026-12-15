using Core;
using Xunit;

namespace Tests;

public class HolidayPeriodsTests
{
    [Fact]
    public void Weeks1To5_usage_period_is_configurable()
    {
        RuleValue[] rules =
        [
            new(HolidayRuleKeys.Weeks1To5UsageMonths,
                18, new DateOnly(2027, 1, 1))
        ];

        var expiry = HolidayPeriods.Weeks1To5ExpiresOn(
            new DateOnly(2027, 9, 1), rules);

        Assert.Equal(new DateOnly(2029, 2, 28), expiry);
    }

    [Fact]
    public void Weeks1To5_earning_start_is_configurable()
    {
        RuleValue[] rules =
        [
            new(HolidayRuleKeys.Weeks1To5EarningStartMonth,
                10, new DateOnly(2027, 1, 1))
        ];

        var expiry = HolidayPeriods.Weeks1To5ExpiresOn(
            new DateOnly(2027, 10, 1), rules);

        Assert.Equal(new DateOnly(2029, 1, 31), expiry);
    }

    [Fact]
    public void Week6_usage_delay_is_configurable()
    {
        RuleValue[] rules =
        [
            new(HolidayRuleKeys.Week6UsageDelayMonths,
                2, new DateOnly(2027, 1, 1))
        ];

        var usableFrom = HolidayPeriods.Week6UsableFrom(
            new DateOnly(2027, 6, 1), rules);

        Assert.Equal(new DateOnly(2028, 3, 1), usableFrom);
    }

    [Fact]
    public void Week6_usage_period_is_configurable()
    {
        RuleValue[] rules =
        [
            new(HolidayRuleKeys.Week6UsageMonths,
                18, new DateOnly(2027, 1, 1))
        ];

        var expiry = HolidayPeriods.Week6ExpiresOn(
            new DateOnly(2027, 6, 1), rules);

        Assert.Equal(new DateOnly(2029, 10, 31), expiry);
    }

    [Fact]
    public void Week6_earning_start_is_configurable()
    {
        RuleValue[] rules =
        [
            new(HolidayRuleKeys.Week6EarningStartMonth,
                3, new DateOnly(2027, 1, 1))
        ];

        var usableFrom = HolidayPeriods.Week6UsableFrom(
            new DateOnly(2027, 6, 1), rules);

        Assert.Equal(new DateOnly(2028, 7, 1), usableFrom);
    }

    [Fact]
    public void Future_rules_do_not_change_previous_earning_months()
    {
        RuleValue[] rules =
        [
            new(HolidayRuleKeys.Weeks1To5UsageMonths,
                16, new DateOnly(2020, 9, 1)),

            new(HolidayRuleKeys.Weeks1To5UsageMonths,
                18, new DateOnly(2027, 1, 1))
        ];

        var previousExpiry = HolidayPeriods.Weeks1To5ExpiresOn(
            new DateOnly(2026, 12, 1), rules);

        var newExpiry = HolidayPeriods.Weeks1To5ExpiresOn(
            new DateOnly(2027, 1, 1), rules);

        Assert.Equal(new DateOnly(2027, 12, 31), previousExpiry);
        Assert.Equal(new DateOnly(2028, 2, 29), newExpiry);
    }
}