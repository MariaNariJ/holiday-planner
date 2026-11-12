namespace Api.Dtos;

public record HolidayRequestDto(
    Guid Id,
    string Account,
    DateOnly FromDate,
    DateOnly ToDate,
    decimal Hours,
    string Status);