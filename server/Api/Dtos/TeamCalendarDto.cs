using System.ComponentModel.DataAnnotations;

namespace Api.Dtos;

// One period away; no comments, private
public record TeamAbsenceDto(
    [property: Required] DateOnly FromDate,
    [property: Required] DateOnly ToDate,
    [property: Required] string Status);

// One employee and periods away
public record TeamMemberDto(
    [property: Required] Guid Id,
    [property: Required] string FullName,
    [property: Required] List<TeamAbsenceDto> Absences);