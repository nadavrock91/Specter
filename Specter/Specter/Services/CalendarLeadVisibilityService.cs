using Specter.Models;
using Microsoft.Maui.Storage;

namespace Specter.Services;

public sealed record CalendarLeadVisibilityPreference(bool HideOldLeads, int Days)
{
    public static CalendarLeadVisibilityPreference Default { get; } = new(false, 30);
}

/// <summary>
/// Owns the persisted Calendar-only expiry preference and the single cutoff
/// rule used by every calendar lead view.
/// </summary>
public static class CalendarLeadVisibilityService
{
    private const string EnabledPreferenceKey = "calendar_hide_old_leads_enabled";
    private const string DaysPreferenceKey = "calendar_hide_old_leads_days";
    private const int MinimumDays = 0;
    private const int MaximumDays = 36500;

    public static CalendarLeadVisibilityPreference GetPreference()
    {
        bool enabled = Preferences.Get(EnabledPreferenceKey, false);
        int days = Math.Clamp(
            Preferences.Get(DaysPreferenceKey, CalendarLeadVisibilityPreference.Default.Days),
            MinimumDays,
            MaximumDays);
        return new CalendarLeadVisibilityPreference(enabled, days);
    }

    public static void SetEnabled(bool enabled) =>
        Preferences.Set(EnabledPreferenceKey, enabled);

    public static void SetDays(int days) =>
        Preferences.Set(DaysPreferenceKey, Math.Clamp(days, MinimumDays, MaximumDays));

    public static bool ShouldShowOnCalendar(
        Client lead,
        CalendarLeadVisibilityPreference preference,
        DateTime? today = null)
    {
        if (lead.IsArchived || !lead.ScheduledDate.HasValue)
            return false;

        if (!preference.HideOldLeads)
            return true;

        DateTime cutoff = (today ?? DateTime.Today).Date.AddDays(-preference.Days);
        return lead.ScheduledDate.Value.Date >= cutoff;
    }

    public static IEnumerable<Client> FilterForCalendar(
        IEnumerable<Client> leads,
        CalendarLeadVisibilityPreference preference,
        DateTime? today = null) =>
        leads.Where(lead => ShouldShowOnCalendar(lead, preference, today));
}
