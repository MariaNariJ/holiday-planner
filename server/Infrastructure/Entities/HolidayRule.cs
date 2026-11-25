using LinqToDB.Mapping;

namespace Infrastructure.Entities;

[Table("holiday_rules")]
public class HolidayRule
{
    [PrimaryKey, Column("id")]
    public Guid Id { get; set; }

    [Column("key"), NotNull]
    public string Key { get; set; } = string.Empty;    // e.g. "weeks_1_5_days_per_month"

    [Column("value")]
    public decimal Value { get; set; }

    [Column("valid_from")]
    public DateOnly ValidFrom { get; set; }

    [Column("created_at", SkipOnInsert = true, SkipOnUpdate = true)]
    public DateTime CreatedAt { get; set; }
}