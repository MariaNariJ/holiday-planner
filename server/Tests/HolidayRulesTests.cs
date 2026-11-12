using Core;

namespace Tests;

public class HolidayRulesTests
{
    // Fixed "today" so the tests give the same result whenever they run.
    private static readonly DateOnly Today = new(2027, 1, 4);

    [Fact]
    public void Validate_ValidRequest_ReturnsNoErrors()
    {
        var errors = HolidayRules.Validate(HolidayRules.Weeks1To5,
            new DateOnly(2027, 3, 1), new DateOnly(2027, 3, 5), 5, 37m, 185m, Today);

        Assert.Empty(errors);
    }

    [Fact]
    public void Validate_DateInThePast_ReturnsError()
    {
        var errors = HolidayRules.Validate(HolidayRules.Weeks1To5,
            new DateOnly(2027, 1, 1), new DateOnly(2027, 1, 1), 1, 7m, 185m, Today);

        Assert.Contains(errors, e => e.Contains("past"));
    }

    [Fact]
    public void Validate_LessThanOneMonthNotice_ReturnsError()
    {
        var errors = HolidayRules.Validate(HolidayRules.Weeks1To5,
            new DateOnly(2027, 1, 20), new DateOnly(2027, 1, 22), 3, 22m, 185m, Today);

        Assert.Contains("Needs 1 month(s) notice.", errors);
    }

    [Fact]
    public void Validate_MainHolidayWithLessThanThreeMonthsNotice_ReturnsError()
    {
        // 15 working days starting in June is a main holiday.
        var today = new DateOnly(2027, 4, 1);

        var errors = HolidayRules.Validate(HolidayRules.Weeks1To5,
            new DateOnly(2027, 6, 1), new DateOnly(2027, 6, 21), 15, 112.5m, 185m, today);

        Assert.Contains("Needs 3 month(s) notice.", errors);
    }

    [Fact]
    public void Validate_MainHolidayWithThreeMonthsNotice_ReturnsNoErrors()
    {
        var today = new DateOnly(2027, 2, 1);

        var errors = HolidayRules.Validate(HolidayRules.Weeks1To5,
            new DateOnly(2027, 6, 1), new DateOnly(2027, 6, 21), 15, 112.5m, 185m, today);

        Assert.Empty(errors);
    }

    [Fact]
    public void Validate_SixthWeekCrossing30April_ReturnsError()
    {
        var errors = HolidayRules.Validate(HolidayRules.Week6,
            new DateOnly(2027, 4, 28), new DateOnly(2027, 5, 3), 4, 29.5m, 37m, Today);

        Assert.Contains(errors, e => e.Contains("6th week"));
    }

    [Fact]
    public void Validate_SixthWeekEndingOn30April_ReturnsNoErrors()
    {
        var errors = HolidayRules.Validate(HolidayRules.Week6,
            new DateOnly(2027, 4, 26), new DateOnly(2027, 4, 30), 5, 37m, 37m, Today);

        Assert.Empty(errors);
    }

    [Fact]
    public void Validate_NotEnoughHours_ReturnsError()
    {
        var errors = HolidayRules.Validate(HolidayRules.Week6,
            new DateOnly(2027, 2, 1), new DateOnly(2027, 2, 8), 6, 44.5m, 37m, Today);

        Assert.Contains(errors, e => e.Contains("Not enough hours"));
    }
}