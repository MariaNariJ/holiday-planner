using System.ComponentModel.DataAnnotations;

namespace Api.Dtos;

// One working day. Times are text like "08:00".
public record WeekdayHoursDto(
    [property: Required] string From,
    [property: Required] string To);