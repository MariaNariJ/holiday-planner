using System.ComponentModel.DataAnnotations;

namespace Api.Dtos;

public record CreateHolidayRequestDto(
    [Required, RegularExpression("weeks_1_5|week_6")] string Account,
    [Required] DateOnly FromDate,
    [Required] DateOnly ToDate,
    [MaxLength(500)] string? Comment,
    TimeOnly? FromTime = null,
    TimeOnly? ToTime = null);