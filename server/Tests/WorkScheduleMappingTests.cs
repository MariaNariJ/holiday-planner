using Api.Services;
using Infrastructure.Entities;

namespace Tests;

public class WorkScheduleMappingTests
{
    private static readonly DateOnly FirstStart = new(2024, 1, 1);
    private static readonly DateOnly SecondStart = new(2027, 1, 4);

    private static readonly DateOnly Monday = new(2026, 11, 23);
    private static readonly DateOnly Wednesday = new(2026, 11, 25);

    // A period where Monday to Friday all have the same times.
    private static WorkSchedule Period(DateOnly validFrom, TimeOnly from, TimeOnly to) => new()
    {
        ValidFrom = validFrom,
        MonFrom = from, MonTo = to,
        TueFrom = from, TueTo = to,
        WedFrom = from, WedTo = to,
        ThuFrom = from, ThuTo = to,
        FriFrom = from, FriTo = to
    };

    [Fact]
    public void The_hours_are_the_time_between_from_and_to()
    {
        var schedule = WorkScheduleMapping.ToScheduleHours([Period(FirstStart, new TimeOnly(8, 0), new TimeOnly(15, 24))]);

        Assert.Equal(7.4m, schedule.HoursOn(Monday));
        Assert.Equal(37m, schedule.WeeklyHours(Monday));
    }

    [Fact]
    public void A_day_without_times_is_0_hours()
    {
        var period = Period(FirstStart, new TimeOnly(8, 0), new TimeOnly(15, 24));
        period.WedFrom = null;
        period.WedTo = null;

        var schedule = WorkScheduleMapping.ToScheduleHours([period]);

        Assert.Equal(0m, schedule.HoursOn(Wednesday));
        Assert.Equal(7.4m, schedule.HoursOn(Monday));
    }

    [Fact]
    public void Each_period_keeps_its_own_hours()
    {
        var schedule = WorkScheduleMapping.ToScheduleHours(
        [
            Period(FirstStart, new TimeOnly(8, 0), new TimeOnly(15, 24)),
            Period(SecondStart, new TimeOnly(8, 0), new TimeOnly(12, 0))
        ]);

        Assert.Equal(7.4m, schedule.HoursOn(Monday));
        Assert.Equal(4m, schedule.HoursOn(SecondStart));
    }

    [Fact]
    public void No_periods_gives_the_default_week()
    {
        var schedule = WorkScheduleMapping.ToScheduleHours([]);

        Assert.Equal(7.5m, schedule.HoursOn(Monday));
        Assert.Equal(37m, schedule.WeeklyHours(Monday));
    }
    
    // 07:45-15:20 is 7.5833 h. Nothing is rounded here: rounding happens only in the API response.
    [Fact]
    public void Hours_are_not_rounded()
    {
        var exact = 455m / 60m;

        Assert.Equal(exact, WorkScheduleMapping.Hours(new TimeOnly(7, 45), new TimeOnly(15, 20)));

        var schedule = WorkScheduleMapping.ToScheduleHours([Period(FirstStart, new TimeOnly(7, 45), new TimeOnly(15, 20))]);

        Assert.Equal(exact, schedule.HoursOn(Monday));
    }
}