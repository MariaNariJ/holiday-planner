namespace Api.Dtos;

// A transfer request, as the employee and accounting see it.
public record TransferRequestDto(
    Guid Id,
    string EmployeeName,
    string Account,
    decimal Hours,
    DateOnly ExpiresOn,
    string Status,
    DateTime CreatedAt,
    DateTime? DecidedAt,
    string? DecisionComment);