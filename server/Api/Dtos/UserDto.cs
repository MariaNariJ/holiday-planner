using System.ComponentModel.DataAnnotations;

namespace Api.Dtos;

// One user as the Employees page shows them.
// WeeklyHours comes from the work schedule that applies today.
public record UserDto(
    [property: Required] Guid Id,
    [property: Required] string FullName,
    [property: Required] string Email,
    [property: Required] string Role,
    [property: Required] DateOnly EmploymentStart,
    [property: Required] decimal WeeklyHours);