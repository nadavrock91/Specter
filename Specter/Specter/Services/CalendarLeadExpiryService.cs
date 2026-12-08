using Microsoft.Maui.Storage;

namespace Specter.Services;

public sealed record CalendarLeadExpiryPreference(bool ExpireOverdueLeads, int Days)
{
    public static CalendarLeadExpiryPreference Default { get; } = new(false, 30);
}

/// <summary>
/// Owns the persisted lead-expiry preference and the single cutoff calculation
/// used by the database expiry transition.
/// </summary>
public static class CalendarLeadExpiryService
{
    private const string EnabledPreferenceKey = "calendar_hide_old_leads_enabled";
    private const string DaysPreferenceKey = "calendar_hide_old_leads_days";
    private const int MinimumDays = 0;
    private const int MaximumDays = 36500;

    public static CalendarLeadExpiryPreference GetPreference()
    {
        bool enabled = Preferences.Get(EnabledPreferenceKey, false);
        int days = Math.Clamp(
            Preferences.Get(DaysPreferenceKey, CalendarLeadExpiryPreference.Default.Days),
            MinimumDays,
            MaximumDays);
        return new CalendarLeadExpiryPreference(enabled, days);
    }

    public static void SetEnabled(bool enabled) =>
        Preferences.Set(EnabledPreferenceKey, enabled);

    public static void SetDays(int days) =>
        Preferences.Set(DaysPreferenceKey, Math.Clamp(days, MinimumDays, MaximumDays));

    public static DateTime GetCutoffDate(
        CalendarLeadExpiryPreference preference,
        DateTime? today = null) =>
        (today ?? DateTime.Today).Date.AddDays(-preference.Days);

    public static bool IsPastCutoff(
        DateTime scheduledDate,
        CalendarLeadExpiryPreference preference,
        DateTime? today = null)
    {
        if (!preference.ExpireOverdueLeads)
            return false;

        return scheduledDate.Date < GetCutoffDate(preference, today);
    }
}
