using SQLite;

namespace Specter.Models;

[Table("home_quick_access_settings")]
public sealed class HomeQuickAccessSetting
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }
    [Indexed]
    public string Username { get; set; } = "";
    public string ButtonCode { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
