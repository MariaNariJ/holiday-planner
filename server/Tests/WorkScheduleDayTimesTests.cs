using Api.Services;
using Infrastructure.Entities;

namespace Tests;

public class WorkScheduleDayTimesTests
{
    private static readonly TimeOnly Start = new(8, 0);
    private static readonly TimeOnly End = new(15, 30);

    // 2026-12-09 is a Wednesday, 2026-12-12 is a Saturday.
    private static readonly DateOnly Wednesday = new(2026, 12, 9);
    private static readonly DateOnly Saturday = new(2026, 12, 12);

    private static WorkSchedule WednesdaySchedule(DateOnly validFrom, TimeOnly? from, TimeOnly? to) =>
        new() { ValidFrom = validFrom, WedFrom = from, WedTo = to };

    [Fact]
    public void Working_weekday_returns_that_days_start_and_end()
    {
        var schedules = new[] { WednesdaySchedule(new DateOnly(2026, 1, 1), Start, End) };

        var (start, end) = WorkScheduleMapping.DayTimes(schedules, Wednesday);

        Assert.Equal(Start, start);
        Assert.Equal(End, end);
    }

    [Fact]
    public void Weekday_without_times_is_a_day_off()
    {
        var schedules = new[] { WednesdaySchedule(new DateOnly(2026, 1, 1), null, null) };

        var (start, end) = WorkScheduleMapping.DayTimes(schedules, Wednesday);

        Assert.Null(start);
        Assert.Null(end);
    }

    [Fact]
    public void Weekend_is_a_day_off()
    {
        var schedules = new[] { WednesdaySchedule(new DateOnly(2026, 1, 1), Start, End) };

        var (start, end) = WorkScheduleMapping.DayTimes(schedules, Saturday);

        Assert.Null(start);
        Assert.Null(end);
    }

    [Fact]
    public void Date_before_the_first_schedule_has_no_times()
    {
        var schedules = new[] { WednesdaySchedule(new DateOnly(2027, 1, 1), Start, End) };

        var (start, end) = WorkScheduleMapping.DayTimes(schedules, Wednesday);

        Assert.Null(start);
        Assert.Null(end);
    }

    [Fact]
    public void Uses_the_schedule_that_applies_on_the_date()
    {
        var older = WednesdaySchedule(new DateOnly(2026, 1, 1), Start, End);
        var newer = WednesdaySchedule(new DateOnly(2026, 12, 1), new TimeOnly(9, 0), new TimeOnly(14, 0));
        var schedules = new[] { older, newer };

        var (startBefore, endBefore) = WorkScheduleMapping.DayTimes(schedules, new DateOnly(2026, 11, 25));
        var (startAfter, endAfter) = WorkScheduleMapping.DayTimes(schedules, Wednesday);

        Assert.Equal(Start, startBefore);
        Assert.Equal(End, endBefore);
        Assert.Equal(new TimeOnly(9, 0), startAfter);
        Assert.Equal(new TimeOnly(14, 0), endAfter);
    }
}