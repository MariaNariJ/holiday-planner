namespace Api.Dtos;

public record PublicHolidayDto(DateOnly Date, string Name);

public record ImportResultDto(int Added);