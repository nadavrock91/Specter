using SQLite;

namespace Specter.Models;

[Table("lead_color_labels")]
public sealed class LeadColorLabel
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }
    public string Username { get; set; } = "";
    public string Name { get; set; } = "";
    public string FillColor { get; set; } = "";
    public string FontColor { get; set; } = "";
    public string Meaning { get; set; } = "";
    public int SortOrder { get; set; }
}
