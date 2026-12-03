using LinqToDB.Mapping;

namespace Infrastructure.Entities;

[Table("holiday_requests")]
public class HolidayRequest
{
    [PrimaryKey, Column("id")]
    public Guid Id { get; set; }

    [Column("user_id")]
    public Guid UserId { get; set; }

    [Column("account"), NotNull]
    public string Account { get; set; } = string.Empty;   // "weeks_1_5" or "week_6"

    [Column("from_date")]
    public DateOnly FromDate { get; set; }

    [Column("to_date")]
    public DateOnly ToDate { get; set; }
    
    [Column("from_time")]
    public TimeOnly? FromTime { get; set; }

    [Column("to_time")]
    public TimeOnly? ToTime { get; set; }

    [Column("hours")]
    public decimal Hours { get; set; }

    [Column("status"), NotNull]
    public string Status { get; set; } = "pending";       // pending, approved, denied, cancelled

    [Column("comment")]
    public string? Comment { get; set; }

    [Column("decided_by")]
    public Guid? DecidedBy { get; set; }

    [Column("decided_at")]
    public DateTime? DecidedAt { get; set; }
    
    [Column("decision_comment")]
    public string? DecisionComment { get; set; }
    
    [Column("created_at", SkipOnInsert = true, SkipOnUpdate = true)]
    public DateTime CreatedAt { get; set; }
}