using System.ComponentModel.DataAnnotations;

namespace Api.Dtos;

// One working day in a request body. Times are text like "08:00".
// Attributes sit on the parameters, because ASP.NET reads this type from a request body.
public record WeekdayHoursInputDto(
    [Required] string From,
    [Required] string To);