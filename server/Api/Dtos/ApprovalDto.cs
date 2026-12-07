using System.ComponentModel.DataAnnotations;

namespace Api.Dtos;

public record ApprovalDto(
    [property: Required] Guid Id,
    [property: Required] string EmployeeName,
    [property: Required] string Account,
    [property: Required] DateOnly FromDate,
    [property: Required] DateOnly ToDate,
    [property: Required] decimal Hours,
    [property: Required] string Status,
    string? Comment,
    DateTime? DecidedAt,
    string? DecisionComment,
    TimeOnly? FromTime = null,
    TimeOnly? ToTime = null);
    