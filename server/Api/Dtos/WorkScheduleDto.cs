namespace Api.Dtos;

// One period of a user's work schedule. It starts on ValidFrom and ends the day
// before the next period starts (ValidTo is null for the latest period).
public record WorkScheduleDto(
    Guid Id,
    DateOnly ValidFrom,
    DateOnly? ValidTo,
    bool IsCurrent,
    WeekdayHoursDto? Monday,
    WeekdayHoursDto? Tuesday,
    WeekdayHoursDto? Wednesday,
    WeekdayHoursDto? Thursday,
    WeekdayHoursDto? Friday);