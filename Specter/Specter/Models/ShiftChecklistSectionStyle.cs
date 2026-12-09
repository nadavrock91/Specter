using SQLite;

namespace Specter.Models;

[Table("shift_checklist_section_styles")]
public class ShiftChecklistSectionStyle
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }
    public string Username { get; set; } = "";
    public string Section { get; set; } = "";
    public int? StylePresetId { get; set; }
    public string? CustomFillColor { get; set; }
    public string? CustomFontColor { get; set; }
}
