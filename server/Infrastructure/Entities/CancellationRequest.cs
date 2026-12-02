using LinqToDB.Mapping;

namespace Infrastructure.Entities;

[Table("cancellation_requests")]
public class CancellationRequest
{
    [PrimaryKey, Column("id")]
    public Guid Id { get; set; }

    [Column("holiday_request_id")]
    public Guid HolidayRequestId { get; set; }

    [Column("requested_by")]
    public Guid RequestedBy { get; set; }

    [Column("status"), NotNull]
    public string Status { get; set; } = "pending";   // pending, approved, denied

    [Column("decided_by")]
    public Guid? DecidedBy { get; set; }

    [Column("decided_at")]
    public DateTime? DecidedAt { get; set; }

    [Column("decision_comment")]
    public string? DecisionComment { get; set; }

    [Column("created_at", SkipOnInsert = true, SkipOnUpdate = true)]
    public DateTime CreatedAt { get; set; }
}