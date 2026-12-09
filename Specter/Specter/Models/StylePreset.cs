using SQLite;

namespace Specter.Models;

[Table("style_presets")]
public class StylePreset
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }
    public string Username { get; set; } = "";
    public string Name { get; set; } = "";
    public string FillColor { get; set; } = "";
    public string FontColor { get; set; } = "";
    public int SortOrder { get; set; }
}
