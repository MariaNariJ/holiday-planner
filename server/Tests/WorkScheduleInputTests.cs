using Api.Dtos;
using Api.Services;
using Xunit;

public class WorkScheduleInputTests
{
    // A valid input: Monday to Friday 08:00-12:00, starting on 2027-01-01.
    private static CreateWorkScheduleDto Valid() => new(
        new DateOnly(2027, 1, 1),
        new WeekdayHoursInputDto("08:00", "12:00"),
        new WeekdayHoursInputDto("08:00", "12:00"),
        new WeekdayHoursInputDto("08:00", "12:00"),
        new WeekdayHoursInputDto("08:00", "12:00"),
        new WeekdayHoursInputDto("08:00", "12:00"));

    [Fact]
    public void Valid_input_has_no_errors()
    {
        var errors = WorkScheduleInput.Validate(Valid());

        Assert.Empty(errors);
    }

    [Fact]
    public void A_missing_date_is_an_error()
    {
        var errors = WorkScheduleInput.Validate(Valid() with { ValidFrom = default });

        var error = Assert.Single(errors);
        Assert.Contains("validFrom", error);
    }

    [Fact]
    public void A_day_without_times_is_allowed()
    {
        var errors = WorkScheduleInput.Validate(Valid() with { Wednesday = null });

        Assert.Empty(errors);
    }

    [Theory]
    [InlineData("12:00", "08:00")] // to before from
    [InlineData("08:00", "08:00")] // to equal to from
    public void To_must_be_after_from(string from, string to)
    {
        var errors = WorkScheduleInput.Validate(Valid() with { Monday = new WeekdayHoursInputDto(from, to) });

        var error = Assert.Single(errors);
        Assert.Contains("monday", error);
    }

    [Theory]
    [InlineData("", "12:00")]
    [InlineData("abc", "12:00")]
    [InlineData("08:00", "25:00")]
    [InlineData("8:00", "12:00")] // must have two digits for the hour
    [InlineData("08.00", "12:00")]
    public void Times_must_be_HH_mm(string from, string to)
    {
        var errors = WorkScheduleInput.Validate(Valid() with { Tuesday = new WeekdayHoursInputDto(from, to) });

        var error = Assert.Single(errors);
        Assert.Contains("tuesday", error);
    }

    [Fact]
    public void Every_problem_is_reported()
    {
        var input = Valid() with
        {
            Monday = new WeekdayHoursInputDto("12:00", "08:00"),
            Friday = new WeekdayHoursInputDto("abc", "12:00"),
        };

        var errors = WorkScheduleInput.Validate(input);

        Assert.Equal(2, errors.Count);
    }

    [Fact]
    public void ToEntity_copies_the_times_and_leaves_a_day_without_times_empty()
    {
        var userId = Guid.NewGuid();
        var input = Valid() with { Wednesday = null };

        var entity = WorkScheduleInput.ToEntity(userId, input);

        Assert.NotEqual(Guid.Empty, entity.Id);
        Assert.Equal(userId, entity.UserId);
        Assert.Equal(new DateOnly(2027, 1, 1), entity.ValidFrom);
        Assert.Equal(new TimeOnly(8, 0), entity.MonFrom);
        Assert.Equal(new TimeOnly(12, 0), entity.MonTo);
        Assert.Null(entity.WedFrom);
        Assert.Null(entity.WedTo);
        Assert.Equal(new TimeOnly(12, 0), entity.FriTo);
    }
}