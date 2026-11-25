using Core;

namespace Tests;

public class HolidayCalculatorTests
{
    // No public holidays in most tests.
    private static readonly HashSet<DateOnly> NoHolidays = [];

    // No schedule at all gives the default week: Mon-Thu 7.5 h, Fri 7 h.
    private static readonly ScheduleHours DefaultWeek = new([]);

    private static SchedulePeriod EveryDay(DateOnly validFrom, decimal hours) =>
        new(validFrom, hours, hours, hours, hours, hours);

    [Fact]
    public void Calculate_FullWeek_Returns5DaysAnd37Hours()
    {
        // 1-5 March 2027 is Monday to Friday.
        var (days, hours) = HolidayCalculator.Calculate(new DateOnly(2027, 3, 1), new DateOnly(2027, 3, 5), NoHolidays, DefaultWeek);

        Assert.Equal(5, days);
        Assert.Equal(37m, hours);
    }

    [Fact]
    public void Calculate_OnlyWeekend_ReturnsZero()
    {
        var (days, hours) = HolidayCalculator.Calculate(new DateOnly(2027, 3, 6), new DateOnly(2027, 3, 7), NoHolidays, DefaultWeek);

        Assert.Equal(0, days);
        Assert.Equal(0m, hours);
    }

    [Fact]
    public void Calculate_PublicHolidayIsNotCounted()
    {
        // Wednesday 3 March is treated as a public holiday.
        var holidays = new HashSet<DateOnly> { new(2027, 3, 3) };

        var (days, hours) = HolidayCalculator.Calculate(new DateOnly(2027, 3, 1), new DateOnly(2027, 3, 5), holidays, DefaultWeek);

        Assert.Equal(4, days);
        Assert.Equal(29.5m, hours);
    }

    [Fact]
    public void Calculate_SameStartAndEnd_CountsOneDay()
    {
        var (days, hours) = HolidayCalculator.Calculate(new DateOnly(2027, 3, 5), new DateOnly(2027, 3, 5), NoHolidays, DefaultWeek);

        Assert.Equal(1, days);
        Assert.Equal(7m, hours);
    }

    [Fact]
    public void Calculate_PartTimeSchedule_CostsTheScheduledHours()
    {
        // Mon-Wed 4 h, Thu and Fri off. A day off costs 0 hours and is not counted as a day.
        var schedule = new ScheduleHours([new SchedulePeriod(new DateOnly(2027, 1, 1), 4m, 4m, 4m, 0m, 0m)]);

        var (days, hours) = HolidayCalculator.Calculate(new DateOnly(2027, 3, 1), new DateOnly(2027, 3, 5), NoHolidays, schedule);

        Assert.Equal(3, days);
        Assert.Equal(12m, hours);
    }

    [Fact]
    public void Calculate_PeriodChangeInTheMiddle_UsesBothPeriods()
    {
        // 7.4 h a day until Tuesday 2 March, then 4 h a day from Wednesday 3 March.
        var schedule = new ScheduleHours(
        [
            EveryDay(new DateOnly(2027, 1, 1), 7.4m),
            EveryDay(new DateOnly(2027, 3, 3), 4m)
        ]);

        var (days, hours) = HolidayCalculator.Calculate(new DateOnly(2027, 3, 1), new DateOnly(2027, 3, 5), NoHolidays, schedule);

        Assert.Equal(5, days);
        Assert.Equal(26.8m, hours); // 7.4 + 7.4 + 4 + 4 + 4
    }

    [Fact]
    public void Calculate_BeforeTheFirstPeriod_CostsNothing()
    {
        var schedule = new ScheduleHours([EveryDay(new DateOnly(2027, 4, 1), 7.4m)]);

        var (days, hours) = HolidayCalculator.Calculate(new DateOnly(2027, 3, 1), new DateOnly(2027, 3, 5), NoHolidays, schedule);

        Assert.Equal(0, days);
        Assert.Equal(0m, hours);
    }
}