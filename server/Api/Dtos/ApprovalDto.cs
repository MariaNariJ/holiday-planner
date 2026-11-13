namespace Api.Dtos;

public record ApprovalDto(
    Guid Id,
    string EmployeeName,
    string Account,
    DateOnly FromDate,
    DateOnly ToDate,
    decimal Hours,
    string Status,
    string? Comment);