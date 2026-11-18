using System.ComponentModel.DataAnnotations;

namespace Api.Dtos;

// [property: Required] tells NSwag the fields are always sent, so TypeScript doesn't mark them optional.
public record HolidayRequestDto(
    [property: Required] Guid Id,
    [property: Required] string Account,
    [property: Required] DateOnly FromDate,
    [property: Required] DateOnly ToDate,
    [property: Required] decimal Hours,
    [property: Required] string Status,
    string? DecisionComment);