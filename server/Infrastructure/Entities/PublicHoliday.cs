using LinqToDB.Mapping;

namespace Infrastructure.Entities;

[Table("public_holidays")]
public class PublicHoliday
{
    [PrimaryKey, Column("id")]
    public Guid Id { get; set; }

    [Column("date")]
    public DateOnly Date { get; set; }

    [Column("name"), NotNull]
    public string Name { get; set; } = string.Empty;   // e.g. "Christmas Day" or "Company day off"
}