using SQLite;

namespace Specter.Models;

[Table("toolbar_items")]
public sealed class ToolbarItemSetting
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }
    [Indexed]
    public string Username { get; set; } = "";
    public string DestinationCode { get; set; } = "";
    public bool IsVisible { get; set; }
    public int SortOrder { get; set; }
    public bool IsVisibleOnHome { get; set; }
    public int HomeSortOrder { get; set; }
    public bool HomeConfigured { get; set; }
    public string HomeSortMode { get; set; } = "az";
    public bool HomeSortAzMigrationApplied { get; set; } = true;
}
