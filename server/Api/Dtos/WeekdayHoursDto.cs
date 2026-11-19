using System.ComponentModel.DataAnnotations;

namespace Api.Dtos;

// One working day. Times are text like "08:00".
public record WeekdayHoursDto(
    [Required] string From,
    [Required] string To);