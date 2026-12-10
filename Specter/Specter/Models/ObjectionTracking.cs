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
    public string Outcome { get; set; } = "";
    public string Words { get; set; } = "";
}

public static class ObjectionOutcomes
{
    public const string Lost = "lost";
    public const string Passed = "passed";
}

public sealed record PendingObjectionEvent(int ObjectionId, string Outcome, string Words);

public sealed record ObjectionSummary(Objection Objection, int LostCount, int PassedCount)
{
    public int TotalCount => LostCount + PassedCount;
}

public sealed record PassedObjectionDetail(
    DateTime LoggedAt,
    string Words,
    string? ClientName);

public sealed record ObjectionLeadTypeCount(
    int? CategoryId,
    string? CategoryName,
    int LostCount,
    int PassedCount);
