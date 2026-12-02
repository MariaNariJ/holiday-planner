using Core;

namespace Tests;

public class PartDayCalculatorTests
{
    // 2026-12-09 is a Wednesday. The working day is 08:00-15:30.
    private static readonly DateOnly Day = new(2026, 12, 9);
    private static readonly TimeOnly Start = new(8, 0);
    private static readonly TimeOnly End = new(15, 30);
    private static readonly ISet<DateOnly> NoHolidays = new HashSet<DateOnly>();

    private static PartDayResult Calc(TimeOnly from, TimeOnly to) =>
        PartDayCalculator.Calculate(Day, from, to, Start, End, NoHolidays);

    [Fact]
    public void Calculate_PartOfDay_ReturnsTheTimeBetweenFromAndTo()
    {
        var result = Calc(new TimeOnly(9, 0), new TimeOnly(11, 30));

        Assert.True(result.IsValid);
        Assert.Null(result.Error);
        Assert.Equal(2.5m, result.Hours);
    }

    [Fact]
    public void Calculate_Minutes_AreExactAndNotRounded()
    {
        var result = Calc(new TimeOnly(8, 0), new TimeOnly(8, 20));

        Assert.Equal(20m / 60m, result.Hours);
    }

    [Fact]
    public void Calculate_WholeWorkingDay_IsAllowed()
    {
        var result = Calc(Start, End);

        Assert.True(result.IsValid);
        Assert.Equal(7.5m, result.Hours);
    }

    [Fact]
    public void Calculate_FromEqualToTo_IsRejected()
    {
        var result = Calc(new TimeOnly(10, 0), new TimeOnly(10, 0));

        Assert.False(result.IsValid);
    }

    [Fact]
    public void Calculate_FromAfterTo_IsRejected()
    {
        var result = Calc(new TimeOnly(12, 0), new TimeOnly(10, 0));

        Assert.False(result.IsValid);
    }

    [Fact]
    public void Calculate_StartsBeforeTheWorkingDay_IsRejected()
    {
        var result = Calc(new TimeOnly(7, 0), new TimeOnly(10, 0));

        Assert.False(result.IsValid);
    }

    [Fact]
    public void Calculate_EndsAfterTheWorkingDay_IsRejected()
    {
        var result = Calc(new TimeOnly(14, 0), new TimeOnly(16, 0));

        Assert.False(result.IsValid);
    }

    [Fact]
    public void Calculate_DayOff_IsRejected()
    {
        var result = PartDayCalculator.Calculate(
            Day, new TimeOnly(9, 0), new TimeOnly(10, 0), null, null, NoHolidays);

        Assert.False(result.IsValid);
    }

    [Fact]
    public void Calculate_PublicHoliday_IsRejected()
    {
        var holidays = new HashSet<DateOnly> { Day };

        var result = PartDayCalculator.Calculate(
            Day, new TimeOnly(9, 0), new TimeOnly(10, 0), Start, End, holidays);

        Assert.False(result.IsValid);
    }
}