namespace Api.Dtos;

// One value of a rule. ValidTo is the day before the next value starts (null for the newest).
public record HolidayRuleDto(
    Guid Id,
    string Key,
    decimal Value,
    DateOnly ValidFrom,
    DateOnly? ValidTo,
    bool IsCurrent);