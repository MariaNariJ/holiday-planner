using System.ComponentModel.DataAnnotations;

namespace Api.Dtos;

// Body for adding a new work schedule period.
// Times are text like "08:00". A day without times is null.
public record CreateWorkScheduleDto(
    [Required] DateOnly ValidFrom,
    WeekdayHoursInputDto? Monday,
    WeekdayHoursInputDto? Tuesday,
    WeekdayHoursInputDto? Wednesday,
    WeekdayHoursInputDto? Thursday,
    WeekdayHoursInputDto? Friday);