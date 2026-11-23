namespace Api.Dtos;

public record PublicHolidayDto(Guid Id, DateOnly Date, string Name, string Kind);

public record ImportResultDto(int Added);

// Body for adding a company day off.
// Attributes sit on the parameters, because ASP.NET reads this type from a request body.
public record CreateCompanyDayDto(
    [System.ComponentModel.DataAnnotations.Required] DateOnly Date,
    [System.ComponentModel.DataAnnotations.Required, System.ComponentModel.DataAnnotations.MaxLength(100)] string Name);