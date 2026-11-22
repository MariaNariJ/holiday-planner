using System.ComponentModel.DataAnnotations;

namespace Api.Dtos;

// Body for creating a user. The first work schedule starts on EmploymentStart.
// The system owner is not created here; there is only one, made by AdminSeeder.
public record CreateUserDto(
    [Required, MaxLength(200)] string FullName,
    [Required, EmailAddress, MaxLength(200)] string Email,
    [Required, RegularExpression("employee|accounting")] string Role,
    [Required] DateOnly EmploymentStart,
    [Required, MinLength(12)] string TemporaryPassword,
    [Required] WeekScheduleInputDto Schedule);

// Monday to Friday; a day without times is null.
public record WeekScheduleInputDto(
    WeekdayHoursInputDto? Monday,
    WeekdayHoursInputDto? Tuesday,
    WeekdayHoursInputDto? Wednesday,
    WeekdayHoursInputDto? Thursday,
    WeekdayHoursInputDto? Friday);