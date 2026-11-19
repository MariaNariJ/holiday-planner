using Api.Services;
using Infrastructure.Entities;
using Xunit;

public class WorkScheduleHistoryTests
{
    private static readonly DateOnly FirstPeriod = new(2024, 1, 1);
    private static readonly DateOnly SecondPeriod = new(2027, 1, 1);

    // A period where Monday to Friday all have the same hours.
    private static WorkSchedule Period(DateOnly validFrom, TimeOnly from, TimeOnly to) => new()
    {
        Id = Guid.NewGuid(),
        UserId = Guid.NewGuid(),
        ValidFrom = validFrom,
        MonFrom = from, MonTo = to,
        TueFrom = from, TueTo = to,
        WedFrom = from, WedTo = to,
        ThuFrom = from, ThuTo = to,
        FriFrom = from, FriTo = to,
    };

    private static List<WorkSchedule> TwoPeriods() =>
    [
        Period(FirstPeriod, new TimeOnly(8, 0), new TimeOnly(15, 24)),
        Period(SecondPeriod, new TimeOnly(8, 0), new TimeOnly(12, 0)),
    ];

    [Fact]
    public void Newest_period_comes_first()
    {
        var result = WorkScheduleHistory.Build(TwoPeriods(), new DateOnly(2026, 6, 1));

        Assert.Equal(2, result.Count);
        Assert.Equal(SecondPeriod, result[0].ValidFrom);
        Assert.Equal(FirstPeriod, result[1].ValidFrom);
    }

    [Fact]
    public void Input_order_does_not_matter()
    {
        var periods = TwoPeriods();
        periods.Reverse();

        var result = WorkScheduleHistory.Build(periods, new DateOnly(2026, 6, 1));

        Assert.Equal(SecondPeriod, result[0].ValidFrom);
        Assert.Equal(FirstPeriod, result[1].ValidFrom);
    }

    [Fact]
    public void ValidTo_is_the_day_before_the_next_period_and_empty_for_the_latest()
    {
        var result = WorkScheduleHistory.Build(TwoPeriods(), new DateOnly(2026, 6, 1));

        Assert.Null(result[0].ValidTo);
        Assert.Equal(new DateOnly(2026, 12, 31), result[1].ValidTo);
    }

    [Theory]
    [InlineData("2023-12-31", false, false)] // before anything has started
    [InlineData("2024-01-01", false, true)]  // first day of the old period
    [InlineData("2026-12-31", false, true)]  // last day of the old period
    [InlineData("2027-01-01", true, false)]  // first day of the new period
    [InlineData("2030-05-05", true, false)]  // long after
    public void IsCurrent_follows_todays_date(string today, bool newIsCurrent, bool oldIsCurrent)
    {
        var result = WorkScheduleHistory.Build(TwoPeriods(), DateOnly.Parse(today));

        Assert.Equal(newIsCurrent, result[0].IsCurrent);
        Assert.Equal(oldIsCurrent, result[1].IsCurrent);
    }

    [Fact]
    public void Times_are_formatted_as_HH_mm_with_leading_zero()
    {
        var result = WorkScheduleHistory.Build(TwoPeriods(), new DateOnly(2026, 6, 1));

        var monday = result[1].Monday;
        Assert.NotNull(monday);
        Assert.Equal("08:00", monday.From);
        Assert.Equal("15:24", monday.To);
    }

    [Fact]
    public void A_day_without_times_is_null()
    {
        var period = Period(FirstPeriod, new TimeOnly(8, 0), new TimeOnly(16, 0));
        period.WedFrom = null;
        period.WedTo = null;

        var result = WorkScheduleHistory.Build([period], new DateOnly(2026, 6, 1));

        Assert.Null(result[0].Wednesday);
        Assert.NotNull(result[0].Tuesday);
        Assert.NotNull(result[0].Thursday);
    }

    [Fact]
    public void No_periods_gives_an_empty_list()
    {
        var result = WorkScheduleHistory.Build([], new DateOnly(2026, 6, 1));

        Assert.Empty(result);
    }
}