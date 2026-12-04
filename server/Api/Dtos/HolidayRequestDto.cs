using System.ComponentModel.DataAnnotations;

namespace Api.Dtos;

// Required = always sent
public record HolidayRequestDto(
    [property: Required] Guid Id,
    [property: Required] string Account,
    [property: Required] DateOnly FromDate,
    [property: Required] DateOnly ToDate,
    [property: Required] decimal Hours,
    [property: Required] string Status,
    string? Comment,
    string? DecisionComment,
    TimeOnly? FromTime = null,
    TimeOnly? ToTime = null,
    string? CancellationStatus = null,
    string? CancellationReason = null);