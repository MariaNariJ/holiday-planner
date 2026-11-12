using Core;

namespace Tests;

public class HolidayCalculatorTests
{
    // No public holidays in most tests.
    private static readonly HashSet<DateOnly> NoHolidays = [];

    [Theory]
    [InlineData(DayOfWeek.Monday, 7.5)]
    [InlineData(DayOfWeek.Thursday, 7.5)]
    [InlineData(DayOfWeek.Friday, 7)]
    [InlineData(DayOfWeek.Saturday, 0)]
    [InlineData(DayOfWeek.Sunday, 0)]
    public void HoursForDay_FollowsWorkSchedule(DayOfWeek day, decimal expected)
    {
        Assert.Equal(expected, HolidayCalculator.HoursForDay(day));
    }

    [Fact]
    public void Calculate_FullWeek_Returns5DaysAnd37Hours()
    {
        // 1–5 March 2027 is Monday to Friday.
        var (days, hours) = HolidayCalculator.Calculate(new DateOnly(2027, 3, 1), new DateOnly(2027, 3, 5), NoHolidays);

        Assert.Equal(5, days);
        Assert.Equal(37m, hours);
    }

    [Fact]
    public void Calculate_OnlyWeekend_ReturnsZero()
    {
        var (days, hours) = HolidayCalculator.Calculate(new DateOnly(2027, 3, 6), new DateOnly(2027, 3, 7), NoHolidays);

        Assert.Equal(0, days);
        Assert.Equal(0m, hours);
    }

    [Fact]
    public void Calculate_PublicHolidayIsNotCounted()
    {
        // Wednesday 3 March is treated as a public holiday.
        var holidays = new HashSet<DateOnly> { new(2027, 3, 3) };

        var (days, hours) = HolidayCalculator.Calculate(new DateOnly(2027, 3, 1), new DateOnly(2027, 3, 5), holidays);
    
        Assert.Equal(4, days);
        Assert.Equal(29.5m, hours);
    }

    [Fact]
    public void Calculate_SameStartAndEnd_CountsOneDay()
    {
        var (days, hours) = HolidayCalculator.Calculate(new DateOnly(2027, 3, 5), new DateOnly(2027, 3, 5), NoHolidays);

        Assert.Equal(1, days);
        Assert.Equal(7m, hours);
    }
}    