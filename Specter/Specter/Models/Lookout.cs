using SQLite;

namespace Specter.Models;

[Table("lookouts")]
public class Lookout
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }
    public string Username { get; set; } = "";
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public int SortOrder { get; set; }
    public DateTime CreatedAt { get; set; }
}

public sealed record LookoutSummary(Lookout Lookout, int LeadCount);
