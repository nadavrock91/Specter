using SQLite;

namespace Specter.Models;

[Table("objections")]
public class Objection
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }
    public string Username { get; set; } = "";
    public string Text { get; set; } = "";
    public DateTime CreatedAt { get; set; }
}

[Table("objection_calls")]
public class ObjectionCall
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }
    public string Username { get; set; } = "";
    public int? CategoryId { get; set; }
    public int? ClientId { get; set; }
    public DateTime LoggedAt { get; set; }
}

[Table("objection_events")]
public class ObjectionEvent
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }
    public string Username { get; set; } = "";
    public int CallId { get; set; }
    public int ObjectionId { get; set; }
    public int? ResponseId { get; set; }
    public string Outcome { get; set; } = "";
    public string Words { get; set; } = "";
}

[Table("objection_responses")]
public class ObjectionResponse
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }
    public string Username { get; set; } = "";
    public int ObjectionId { get; set; }
    public string Text { get; set; } = "";
    public DateTime CreatedAt { get; set; }
}

public static class ObjectionOutcomes
{
    public const string Lost = "lost";
    public const string Passed = "passed";
}

public sealed record PendingObjectionEvent(
    int ObjectionId,
    int? ResponseId,
    string Outcome,
    string Words);

public sealed record ObjectionSummary(Objection Objection, int LostCount, int PassedCount)
{
    public int TotalCount => LostCount + PassedCount;
}

public sealed record ObjectionResponseEffectiveness(
    ObjectionResponse? Response,
    int WorkedCount,
    int DidntWorkCount)
{
    public int TotalCount => WorkedCount + DidntWorkCount;
    public double WorkedRate => TotalCount == 0 ? 0 : (double)WorkedCount / TotalCount;
    public bool IsLowData => TotalCount < 3;
}

public sealed record ObjectionResponseHistory(
    DateTime LoggedAt,
    string Outcome,
    string? ClientName);

public sealed record ObjectionLeadTypeCount(
    int? CategoryId,
    string? CategoryName,
    int LostCount,
    int PassedCount);
