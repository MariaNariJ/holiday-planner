using Core;

namespace Tests;

public class ScheduleHoursTests
{
    private static readonly DateOnly FirstStart = new(2024, 1, 1);   // a Monday
    private static readonly DateOnly SecondStart = new(2027, 1, 4);  // a Monday

    // Mon-Fri 7.4 h each = 37 h a week.
    private static SchedulePeriod FullTime(DateOnly validFrom) => new(validFrom, 7.4m, 7.4m, 7.4m, 7.4m, 7.4m);

    // Mon-Wed 4 h, Thu and Fri off = 12 h a week.
    private static SchedulePeriod PartTime(DateOnly validFrom) => new(validFrom, 4m, 4m, 4m, 0m, 0m);

    [Fact]
    public void HoursOn_gives_the_hours_of_that_weekday()
    {
        var schedule = new ScheduleHours([new SchedulePeriod(FirstStart, 7.5m, 6m, 5m, 4m, 3m)]);

        Assert.Equal(7.5m, schedule.HoursOn(new DateOnly(2026, 11, 23))); // Monday
        Assert.Equal(6m, schedule.HoursOn(new DateOnly(2026, 11, 24)));   // Tuesday
        Assert.Equal(5m, schedule.HoursOn(new DateOnly(2026, 11, 25)));   // Wednesday
        Assert.Equal(4m, schedule.HoursOn(new DateOnly(2026, 11, 26)));   // Thursday
        Assert.Equal(3m, schedule.HoursOn(new DateOnly(2026, 11, 27)));   // Friday
    }

    [Theory]
    [InlineData("2026-11-28")] // Saturday
    [InlineData("2026-11-29")] // Sunday
    public void A_weekend_is_0_hours(string date)
    {
        var schedule = new ScheduleHours([FullTime(FirstStart)]);

        Assert.Equal(0m, schedule.HoursOn(DateOnly.Parse(date)));
    }

    [Fact]
    public void A_day_off_in_the_period_is_0_hours()
    {
        var schedule = new ScheduleHours([PartTime(FirstStart)]);

        Assert.Equal(0m, schedule.HoursOn(new DateOnly(2026, 11, 26))); // Thursday
    }

    [Fact]
    public void Before_the_first_period_both_are_0()
    {
        var schedule = new ScheduleHours([FullTime(FirstStart)]);
        var beforeStart = new DateOnly(2023, 12, 29); // a Friday, so it is not 0 just because of the weekend

        Assert.Equal(0m, schedule.HoursOn(beforeStart));
        Assert.Equal(0m, schedule.WeeklyHours(beforeStart));
    }

    [Fact]
    public void A_period_applies_from_its_first_day()
    {
        var schedule = new ScheduleHours([FullTime(FirstStart)]);

        Assert.Equal(7.4m, schedule.HoursOn(FirstStart));
    }

    [Fact]
    public void The_old_period_applies_until_the_day_before_the_next_one_starts()
    {
        var schedule = new ScheduleHours([FullTime(FirstStart), PartTime(SecondStart)]);

        Assert.Equal(7.4m, schedule.HoursOn(new DateOnly(2027, 1, 1))); // Friday, old period
        Assert.Equal(4m, schedule.HoursOn(SecondStart));                // Monday, new period
    }

    [Fact]
    public void WeeklyHours_is_the_Monday_to_Friday_total_of_the_period_on_that_date()
    {
        var schedule = new ScheduleHours([FullTime(FirstStart), PartTime(SecondStart)]);

        Assert.Equal(37m, schedule.WeeklyHours(new DateOnly(2026, 11, 25)));
        Assert.Equal(12m, schedule.WeeklyHours(SecondStart));
    }

    [Fact]
    public void The_order_of_the_periods_does_not_matter()
    {
        var schedule = new ScheduleHours([PartTime(SecondStart), FullTime(FirstStart)]);

        Assert.Equal(7.4m, schedule.HoursOn(new DateOnly(2026, 11, 25)));
        Assert.Equal(4m, schedule.HoursOn(SecondStart));
    }

    [Fact]
    public void With_no_schedule_at_all_the_default_week_applies()
    {
        var schedule = new ScheduleHours([]);

        Assert.Equal(7.5m, schedule.HoursOn(new DateOnly(2026, 11, 23))); // Monday
        Assert.Equal(7m, schedule.HoursOn(new DateOnly(2026, 11, 27)));   // Friday
        Assert.Equal(0m, schedule.HoursOn(new DateOnly(2026, 11, 28)));   // Saturday
        Assert.Equal(37m, schedule.WeeklyHours(new DateOnly(2026, 11, 25)));
    }
}