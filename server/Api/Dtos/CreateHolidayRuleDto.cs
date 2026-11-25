using System.ComponentModel.DataAnnotations;

namespace Api.Dtos;

// Body for a new value of a rule.
// Attributes sit on the parameters, because ASP.NET reads this type from a request body.
public record CreateHolidayRuleDto(
    [Required] string Key,
    [Range(0, 1000)] decimal Value,
    [Required] DateOnly ValidFrom);