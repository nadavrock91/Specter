using SQLite;

namespace Specter.Models;

[Table("clients")]
public class Client
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }
    public string Username { get; set; } = "";
    public string Title { get; set; } = "";
    public string Name { get; set; } = "";
    public string PhoneNumber { get; set; } = "";
    public string ClientNumber { get; set; } = "";
    public string Notes { get; set; } = "";
    public DateTime? ScheduledDate { get; set; } = null;
    public int ClosingChance { get; set; } = 50;
    public bool IsArchived { get; set; } = false;
    public DateTime? ArchivedAt { get; set; } = null;
    public bool IsExpired { get; set; } = false;
    public bool IsMustCall { get; set; } = false;
    public DateTime? MustCallSetAt { get; set; } = null;
    public DateTime? ExpiredAt { get; set; } = null;
    public int? LookoutId { get; set; } = null;
    public DateTime? LookoutAddedAt { get; set; } = null;
    public string LookoutNote { get; set; } = "";
    public string ArchiveOutcome { get; set; } = "";
    public string SaleConducs { get; set; } = "";
    public int CallAttemptCount { get; set; } = 0;
    public DateTime? LastCalledDate { get; set; } = null;
    public bool AutoArchiveEnabled { get; set; } = false;
    public int? AutoArchiveDays { get; set; } = null;
    public DateTime? AutoArchiveResetAt { get; set; } = null;
    public int? CategoryId { get; set; } = null;
    public int? LabelId { get; set; } = null;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
