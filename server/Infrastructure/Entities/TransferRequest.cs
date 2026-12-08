using LinqToDB.Mapping;

namespace Infrastructure.Entities;

[Table(tableName: "transfer_requests")]
public class TransferRequest
{
    [PrimaryKey, Column(columnName: "id")]
    public Guid Id { get; set; }

    [Column(columnName: "requested_by")]
    public Guid RequestedBy { get; set; }

    [Column(columnName: "account"), NotNull]
    public string Account { get; set; } = string.Empty;   // "weeks_1_5" or "week_6"

    [Column(columnName: "hours")]
    public decimal Hours { get; set; }

    // The date the holiday being moved would normally expire
    [Column(columnName: "expires_on")]
    public DateOnly ExpiresOn { get; set; }

    [Column(columnName: "status"), NotNull]
    public string Status { get; set; } = "pending";   // pending, approved, denied

    [Column(columnName: "decided_by")]
    public Guid? DecidedBy { get; set; }

    [Column(columnName: "decided_at")]
    public DateTime? DecidedAt { get; set; }

    [Column(columnName: "decision_comment")]
    public string? DecisionComment { get; set; }

    [Column(columnName: "created_at", SkipOnInsert = true, SkipOnUpdate = true)]
    public DateTime CreatedAt { get; set; }
}