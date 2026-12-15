using System.ComponentModel.DataAnnotations;

namespace Api.Dtos;

public record ApplyHolidayPresetDto(
    [Required] string Preset,
    [Required] DateOnly ValidFrom);