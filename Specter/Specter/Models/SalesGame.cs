using SQLite;

namespace Specter.Models;

[Table("sales_game_interviews")]
public sealed class SalesGameInterview
{
    [PrimaryKey, AutoIncrement] public int Id { get; set; }
    [Indexed] public string Username { get; set; } = "";
    public DateTime StartedAt { get; set; } = DateTime.UtcNow;
    public int QuestionCount { get; set; }
    public string Focus { get; set; } = "";
    public string Transcript { get; set; } = "";
    public bool ExtractionApplied { get; set; }
}

[Table("sales_game_points")]
public sealed class SalesGamePoint
{
    [PrimaryKey, AutoIncrement] public int Id { get; set; }
    [Indexed] public string Username { get; set; } = "";
    public string Text { get; set; } = "";
    public int Priority { get; set; } = 3;
    public string Category { get; set; } = "";
    public bool IsArchived { get; set; }
    public int? InterviewId { get; set; }
    public int? ReplacedByPointId { get; set; }
    public int? ReplacesPointId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

[Table("sales_game_exports")]
public sealed class SalesGameExport
{
    [PrimaryKey] public string Id { get; set; } = "";
    [Indexed] public string Username { get; set; } = "";
    public DateTime SnapshotAt { get; set; } = DateTime.UtcNow;
    public string LeadIdsJson { get; set; } = "[]";
}

[Table("sales_game_priorities")]
public sealed class SalesGamePriority
{
    [PrimaryKey] public int LeadId { get; set; }
    public string Username { get; set; } = "";
    public string ExportId { get; set; } = "";
    public DateTime AcceptedAt { get; set; }
    public int Score { get; set; }
    public string Reason { get; set; } = "";
}

[Table("sales_game_focus")]
public sealed class SalesGameFocus
{
    [PrimaryKey, AutoIncrement] public int Id { get; set; }
    [Indexed] public string Username { get; set; } = "";
    public string ExportId { get; set; } = "";
    public DateTime AcceptedAt { get; set; }
    public string Title { get; set; } = "";
    public string Reason { get; set; } = "";
    public bool IsDismissed { get; set; }
}

[Table("sales_game_recommendation_state")]
public sealed class SalesGameRecommendationState
{
    [PrimaryKey] public string Username { get; set; } = "";
    public string ExportId { get; set; } = "";
    public DateTime AcceptedAt { get; set; }
}
