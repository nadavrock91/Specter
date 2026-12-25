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
    public int? RuleId { get; set; }
    public string SourceKind { get; set; } = "";
    public int? SourceId { get; set; }
    public string StatCode { get; set; } = "";
    public int Units { get; set; } = 1;
    public int PointsPerUnit { get; set; }
    public string TriggerCode { get; set; } = "live";
    public string ChecklistSection { get; set; } = "";
    public string RuleType { get; set; } = "per_unit";
    public string DenominatorStatCode { get; set; } = "";
    public int NumeratorCount { get; set; }
    public int DenominatorCount { get; set; }
    public string RatioPercent { get; set; } = "";
    public int TargetCount { get; set; }
    public string Percentage { get; set; } = "";
    public string PointsPerPercentagePoint { get; set; } = "";
    public string MinimumPercentage { get; set; } = "";
    public string MaximumPercentage { get; set; } = "";
    public int FlatBonus { get; set; }
    public string TargetPercentage { get; set; } = "";
    public int GoalPoints { get; set; }
}

[Table("reward_rules")]
public class RewardRule
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }
    [Indexed]
    public string Username { get; set; } = "";
    public string Purpose { get; set; } = "";
    public string StatCode { get; set; } = "";
    public string TriggerCode { get; set; } = "live";
    public string ChecklistSection { get; set; } = "";
    public int PointsPerUnit { get; set; }
    public bool IsEnabled { get; set; } = true;
    public bool IsDeleted { get; set; }
    public int SortOrder { get; set; }
    public string RuleType { get; set; } = "per_unit";
    public string DenominatorStatCode { get; set; } = "";
    public string Percentage { get; set; } = "";
    public string PointsPerPercentagePoint { get; set; } = "";
    public string MinimumPercentage { get; set; } = "";
    public string MaximumPercentage { get; set; } = "";
    public int FlatBonus { get; set; }
    public int TargetCount { get; set; }
    public string TargetPercentage { get; set; } = "";
    public int GoalPoints { get; set; }
}

[Table("stat_occurrences")]
public class StatOccurrence
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }
    [Indexed]
    public string Username { get; set; } = "";
    public string StatCode { get; set; } = "";
    public int? ClientId { get; set; }
    // Null means a call recorded before category snapshots existed; zero means no category.
    public int? CallCategoryId { get; set; }
    public string? CallCategoryName { get; set; }
    public DateTime? OccurredAt { get; set; }
    public string LocalDate { get; set; } = "";
    public int? LegacyPointEventId { get; set; }
    public string SourceKind { get; set; } = "";
    public int? SourceId { get; set; }
}
