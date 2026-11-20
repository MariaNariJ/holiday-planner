using System.Globalization;
using Api.Dtos;
using Infrastructure.Entities;

namespace Api.Services;

// Checks the body of a new work schedule period and turns it into a database row.
public static class WorkScheduleInput
{
    // Returns a list of problems. An empty list means the input is valid.
    public static List<string> Validate(CreateWorkScheduleDto input)
    {
        var errors = new List<string>();

        if (input.ValidFrom == default)
            errors.Add("validFrom is required.");

        foreach (var (name, hours) in Days(input))
        {
            if (hours is null)
                continue; // a day without times is allowed

            var from = ParseTime(hours.From);
            var to = ParseTime(hours.To);

            if (from is null || to is null)
                errors.Add($"{name}: from and to must both be times like \"08:00\".");
            else if (to.Value <= from.Value)
                errors.Add($"{name}: to must be after from.");
        }

        return errors;
    }

    // Only call this after Validate has returned no errors.
    public static WorkSchedule ToEntity(Guid userId, CreateWorkScheduleDto input)
    {
        var (monFrom, monTo) = Times(input.Monday);
        var (tueFrom, tueTo) = Times(input.Tuesday);
        var (wedFrom, wedTo) = Times(input.Wednesday);
        var (thuFrom, thuTo) = Times(input.Thursday);
        var (friFrom, friTo) = Times(input.Friday);

        return new WorkSchedule
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            ValidFrom = input.ValidFrom,
            MonFrom = monFrom, MonTo = monTo,
            TueFrom = tueFrom, TueTo = tueTo,
            WedFrom = wedFrom, WedTo = wedTo,
            ThuFrom = thuFrom, ThuTo = thuTo,
            FriFrom = friFrom, FriTo = friTo,
        };
    }

    private static IEnumerable<(string Name, WeekdayHoursInputDto? Hours)> Days(CreateWorkScheduleDto input) =>
    [
        ("monday", input.Monday),
        ("tuesday", input.Tuesday),
        ("wednesday", input.Wednesday),
        ("thursday", input.Thursday),
        ("friday", input.Friday),
    ];

    private static (TimeOnly? From, TimeOnly? To) Times(WeekdayHoursInputDto? day)
    {
        if (day is null)
            return (null, null);

        return (ParseTime(day.From), ParseTime(day.To));
    }

    private static TimeOnly? ParseTime(string? text) =>
        TimeOnly.TryParseExact(text, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var time)
            ? time
            : null;
}