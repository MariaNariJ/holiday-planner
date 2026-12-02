namespace Api.Dtos;

// What accounting sees in the list of cancellation requests.
public record CancellationRequestDto(
    Guid Id,
    Guid HolidayRequestId,
    string EmployeeName,
    string Account,
    DateOnly FromDate,
    DateOnly ToDate,
    decimal Hours,
    string Status,
    DateTime CreatedAt,
    DateTime? DecidedAt,
    string? DecisionComment);