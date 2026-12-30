using SQLite;

namespace Specter.Models;

[Table("lead_setup_settings")]
public sealed class LeadSetupSettings
{
    [PrimaryKey]
    public string Username { get; set; } = "";
    public bool ExpiryEnabled { get; set; }
    public int ExpiryDays { get; set; } = 30;
    public bool AutoArchiveNewLeads { get; set; }
    public int AutoArchiveDefaultDays { get; set; } = 30;
    public bool AskPointsWhenCreatingChecklistItems { get; set; } = true;
}
