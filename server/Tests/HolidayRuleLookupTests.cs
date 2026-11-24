using Core;
using Xunit;

public class HolidayRuleLookupTests
{
    private static readonly List<RuleValue> Rules =
    [
        new(HolidayRuleKeys.Weeks1To5DaysPerMonth, 2.08m, new DateOnly(2020, 9, 1)),
        new(HolidayRuleKeys.Weeks1To5DaysPerMonth, 2.16m, new DateOnly(2027, 1, 1)),
        new(HolidayRuleKeys.Week6HoursPerMonth, 3.083m, new DateOnly(2020, 9, 1)),
    ];

    [Theory]
    [InlineData("2026-12-31", 2.08)] // the day before the new value: old value
    [InlineData("2027-01-01", 2.16)] // the first day of the new value
    [InlineData("2030-06-15", 2.16)] // long after: still the newest value
    public void The_newest_value_that_has_started_applies(string date, double expected)
    {
        var value = HolidayRuleLookup.ValueOn(Rules, HolidayRuleKeys.Weeks1To5DaysPerMonth, DateOnly.Parse(date));

        Assert.Equal((decimal)expected, value);
    }

    [Fact]
    public void Before_the_first_value_there_is_no_value()
    {
        var value = HolidayRuleLookup.ValueOn(Rules, HolidayRuleKeys.Weeks1To5DaysPerMonth, new DateOnly(2020, 8, 31));

        Assert.Null(value);
    }

    [Fact]
    public void Other_rules_are_not_mixed_in()
    {
        var value = HolidayRuleLookup.ValueOn(Rules, HolidayRuleKeys.Week6HoursPerMonth, new DateOnly(2027, 6, 1));

        Assert.Equal(3.083m, value);
    }

    [Fact]
    public void An_unknown_rule_has_no_value()
    {
        Assert.Null(HolidayRuleLookup.ValueOn(Rules, "unknown_rule", new DateOnly(2027, 1, 1)));
    }
}