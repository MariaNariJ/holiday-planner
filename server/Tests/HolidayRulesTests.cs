using Core;

namespace Tests;

public class HolidayRulesTests
{
    // Fixed "today" so the tests give the same result whenever they run.
    private static readonly DateOnly Today = new(2027, 1, 4);

    // Plenty of holiday, so only the rule being tested can fail.
    private static readonly BalanceCheck Plenty = new(20m, 20m, 5m);
    private static readonly HolidayValidationRules DefaultRules = new(15, 3, 1);

    [Fact]
    public void Validate_ValidRequest_ReturnsNoErrors()
    {
        var errors = HolidayRules.Validate(HolidayRules.Weeks1To5,
            new DateOnly(2027, 3, 1), new DateOnly(2027, 3, 5), 5, Plenty, Today, DefaultRules);

        Assert.Empty(errors);
    }

    [Fact]
    public void Validate_DateInThePast_ReturnsError()
    {
        var errors = HolidayRules.Validate(HolidayRules.Weeks1To5,
            new DateOnly(2027, 1, 1), new DateOnly(2027, 1, 1), 1, Plenty, Today,  DefaultRules);

        Assert.Contains(errors, e => e.Contains("past"));
    }

    [Fact]
    public void Validate_LessThanOneMonthNotice_ReturnsError()
    {
        var errors = HolidayRules.Validate(HolidayRules.Weeks1To5,
            new DateOnly(2027, 1, 20), new DateOnly(2027, 1, 22), 3, Plenty, Today,  DefaultRules);

        Assert.Contains("Needs 1 month(s) notice.", errors);
    }

    [Fact]
    public void Validate_MainHolidayWithLessThanThreeMonthsNotice_ReturnsError()
    {
        // 15 working days starting in June is a main holiday.
        var today = new DateOnly(2027, 4, 1);

        var errors = HolidayRules.Validate(HolidayRules.Weeks1To5,
            new DateOnly(2027, 6, 1), new DateOnly(2027, 6, 21), 15, Plenty, today, DefaultRules);

        Assert.Contains("Needs 3 month(s) notice.", errors);
    }

    [Fact]
    public void Validate_MainHolidayWithThreeMonthsNotice_ReturnsNoErrors()
    {
        var today = new DateOnly(2027, 2, 1);

        var errors = HolidayRules.Validate(HolidayRules.Weeks1To5,
            new DateOnly(2027, 6, 1), new DateOnly(2027, 6, 21), 15, Plenty, today, DefaultRules);

        Assert.Empty(errors);
    }

    [Fact]
    public void Validate_SixthWeekCrossing30April_ReturnsError()
    {
        var errors = HolidayRules.Validate(HolidayRules.Week6,
            new DateOnly(2027, 4, 28), new DateOnly(2027, 5, 3), 4, Plenty, Today, DefaultRules);

        Assert.Contains(errors, e => e.Contains("6th week"));
    }

    [Fact]
    public void Validate_SixthWeekEndingOn30April_ReturnsNoErrors()
    {
        var errors = HolidayRules.Validate(HolidayRules.Week6,
            new DateOnly(2027, 4, 26), new DateOnly(2027, 4, 30), 5, Plenty, Today, DefaultRules);

        Assert.Empty(errors);
    }

    [Fact]
    public void Validate_ExactlyOneWeekOfDebt_IsAllowed()
    {
        var errors = HolidayRules.Validate(HolidayRules.Weeks1To5,
            new DateOnly(2027, 3, 1), new DateOnly(2027, 3, 5), 5, new BalanceCheck(-5m, 10m, 5m), Today, DefaultRules);

        Assert.Empty(errors);
    }

    [Fact]
    public void Validate_AlmostExactlyOneWeekOfDebt_IsAllowed()
    {
        // 4.9999… working days from dividing hours, rounded to 5.00
        var errors = HolidayRules.Validate(HolidayRules.Weeks1To5,
            new DateOnly(2027, 3, 1), new DateOnly(2027, 3, 5), 5, new BalanceCheck(-5.0000001m, 10m, 5m), Today, DefaultRules);

        Assert.Empty(errors);
    }

    [Fact]
    public void Validate_MoreThanOneWeekOfDebt_ReturnsError()
    {
        var errors = HolidayRules.Validate(HolidayRules.Weeks1To5,
            new DateOnly(2027, 3, 1), new DateOnly(2027, 3, 5), 5, new BalanceCheck(-5.5m, 10m, 5m), Today, DefaultRules);

        Assert.Contains(errors, e => e.Contains("holiday debt"));
    }

    [Fact]
    public void Validate_NegativeOn31August_ReturnsError()
    {
        var errors = HolidayRules.Validate(HolidayRules.Weeks1To5,
            new DateOnly(2027, 3, 1), new DateOnly(2027, 3, 5), 5, new BalanceCheck(2m, -0.5m, 5m), Today, DefaultRules);

        Assert.Contains(errors, e => e.Contains("31 August"));
    }

    [Fact]
    public void Validate_SixthWeekCannotGoIntoDebt()
    {
        var errors = HolidayRules.Validate(HolidayRules.Week6,
            new DateOnly(2027, 2, 1), new DateOnly(2027, 2, 5), 5, new BalanceCheck(-1m, 20m, 5m), Today, DefaultRules);

        Assert.Contains(errors, e => e.Contains("6th week holiday"));
    }
    [Fact]
    public void Validate_ChangedMainHolidayNotice_UsesConfiguredValue()
    {
        var today = new DateOnly(2027, 4, 1);
        var rules = new HolidayValidationRules(15, 2, 1);

        var errors = HolidayRules.Validate(HolidayRules.Weeks1To5,
            new DateOnly(2027, 6, 1), new DateOnly(2027, 6, 21),
            15, Plenty, today, rules);

        Assert.Empty(errors);
    }

    [Fact]
    public void Validate_ChangedOtherHolidayNotice_UsesConfiguredValue()
    {
        var rules = new HolidayValidationRules(15, 3, 0);

        var errors = HolidayRules.Validate(HolidayRules.Weeks1To5,
            new DateOnly(2027, 1, 20), new DateOnly(2027, 1, 22),
            3, Plenty, Today, rules);

        Assert.Empty(errors);
    }

    [Fact]
    public void Validate_ChangedMainHolidayDuration_UsesConfiguredValue()
    {
        var today = new DateOnly(2027, 4, 1);
        var rules = new HolidayValidationRules(10, 3, 1);

        var errors = HolidayRules.Validate(HolidayRules.Weeks1To5,
            new DateOnly(2027, 6, 1), new DateOnly(2027, 6, 14),
            10, Plenty, today, rules);

        Assert.Contains("Needs 3 month(s) notice.", errors);
    }
}