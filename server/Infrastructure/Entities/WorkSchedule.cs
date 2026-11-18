using LinqToDB.Mapping;

namespace Infrastructure.Entities;

[Table("work_schedules")]
public class WorkSchedule
{
    [PrimaryKey, Column("id")]
    public Guid Id { get; set; }

    [Column("user_id")]
    public Guid UserId { get; set; }

    [Column("valid_from")]
    public DateOnly ValidFrom { get; set; }

    [Column("mon_from")]
    public TimeOnly? MonFrom { get; set; }

    [Column("mon_to")]
    public TimeOnly? MonTo { get; set; }

    [Column("tue_from")]
    public TimeOnly? TueFrom { get; set; }

    [Column("tue_to")]
    public TimeOnly? TueTo { get; set; }

    [Column("wed_from")]
    public TimeOnly? WedFrom { get; set; }

    [Column("wed_to")]
    public TimeOnly? WedTo { get; set; }

    [Column("thu_from")]
    public TimeOnly? ThuFrom { get; set; }

    [Column("thu_to")]
    public TimeOnly? ThuTo { get; set; }

    [Column("fri_from")]
    public TimeOnly? FriFrom { get; set; }

    [Column("fri_to")]
    public TimeOnly? FriTo { get; set; }

    [Column("created_at", SkipOnInsert = true, SkipOnUpdate = true)]
    public DateTime CreatedAt { get; set; }
}