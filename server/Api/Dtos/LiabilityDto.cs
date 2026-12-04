namespace Api.Dtos;

// Remaining holiday in hours, rounded to 2 decimals. Hours only, no money.
public record EmployeeLiabilityDto(Guid UserId, string FullName, decimal Weeks1To5Hours, decimal Week6Hours);

public record LiabilityDto(
    DateOnly Date,
    List<EmployeeLiabilityDto> Employees,
    decimal TotalWeeks1To5Hours,
    decimal TotalWeek6Hours);