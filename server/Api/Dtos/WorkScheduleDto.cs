using System.ComponentModel.DataAnnotations;

namespace Api.Dtos;

public record WorkScheduleDto(
    [property: Required] Guid Id,
    [property: Required] DateOnly ValidFrom,
    DateOnly? ValidTo,
    [property: Required] bool IsCurrent,
    WeekdayHoursDto? Monday,
    WeekdayHoursDto? Tuesday,
    WeekdayHoursDto? Wednesday,
    WeekdayHoursDto? Thursday,
    WeekdayHoursDto? Friday);