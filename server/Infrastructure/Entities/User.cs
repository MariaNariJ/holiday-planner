using LinqToDB.Mapping;

namespace Infrastructure.Entities;

[Table("users")]
public class User
{
    [PrimaryKey, Column("id")]
    public Guid Id { get; set; }

    [Column("email"), NotNull]
    public string Email { get; set; } = string.Empty;

    [Column("password_hash"), NotNull]
    public string PasswordHash { get; set; } = string.Empty;

    [Column("full_name"), NotNull]
    public string FullName { get; set; } = string.Empty;

    [Column("role"), NotNull]
    public string Role { get; set; } = string.Empty;   // "employee" or "accounting"

    [Column("employment_start")]
    public DateOnly EmploymentStart { get; set; }
    
    [Column("must_change_password"), NotNull]
    public bool MustChangePassword { get; set; }

    [Column("created_at", SkipOnInsert = true, SkipOnUpdate = true)]
    public DateTime CreatedAt { get; set; }
}