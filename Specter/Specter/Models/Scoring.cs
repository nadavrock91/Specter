using SQLite;

namespace Specter.Models;

[Table("scoring_versions")]
public class ScoringVersion
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }
    [Indexed]
    public string Username { get; set; } = "";
    public DateTime CreatedAt { get; set; }
    public string Note { get; set; } = "";
    public bool IsActive { get; set; }
}

[Table("scoring_rules")]
public class ScoringRule
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }
    [Indexed]
    public int VersionId { get; set; }
    public string ActionCode { get; set; } = "";
    public int Points { get; set; }
}

[Table("point_events")]
public class PointEvent
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }
    [Indexed]
    public string Username { get; set; } = "";
    public string ActionCode { get; set; } = "";
    public int? ClientId { get; set; }
    public DateTime OccurredAt { get; set; }
    [Indexed]
    public string LocalDate { get; set; } = "";
    public int VersionId { get; set; }
    public int Points { get; set; }
}
