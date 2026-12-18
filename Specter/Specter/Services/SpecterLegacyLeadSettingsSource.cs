using Microsoft.Maui.Storage;
using Specter.Models;

namespace Specter.Services;

public sealed class SpecterLegacyLeadSettingsSource : ILegacyLeadSettingsSource
{
    public LegacyLeadSettingsImport Capture() => new(new LeadSetupSettings
        {
            ExpiryEnabled = Preferences.Get("calendar_hide_old_leads_enabled", false),
            ExpiryDays = Math.Clamp(Preferences.Get("calendar_hide_old_leads_days", 30), 0, 36500),
            AutoArchiveNewLeads = Preferences.Get("lead_auto_archive_new_enabled", false),
            AutoArchiveDefaultDays = Preferences.Get("lead_auto_archive_default_days", 30)
        }, ClearLegacyPreferences);

    private static void ClearLegacyPreferences()
    {
        Preferences.Remove("calendar_hide_old_leads_enabled");
        Preferences.Remove("calendar_hide_old_leads_days");
        Preferences.Remove("lead_auto_archive_new_enabled");
        Preferences.Remove("lead_auto_archive_default_days");
    }
}
