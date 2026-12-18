using SQLite;

namespace Specter.Models;

[Table("shift_checklist_items")]
public class ShiftChecklistItem
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }
    public string Username { get; set; } = "";
    public string Section { get; set; } = "";
    public string Text { get; set; } = "";
    public string ItemType { get; set; } = ShiftChecklistItemTypes.Tick;
    public bool IsDeleted { get; set; }
    public int SortOrder { get; set; }
    public int? StylePresetId { get; set; }
    public string? CustomFillColor { get; set; }
    public string? CustomFontColor { get; set; }
}

public static class ShiftChecklistItemTypes
{
    public const string Tick = "tick";
    public const string Number = "number";
}

public static class ShiftChecklistSections
{
    public const string Start = "start";
    public const string End = "end";
}
