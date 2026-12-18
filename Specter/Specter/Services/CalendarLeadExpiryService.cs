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
    private const int MinimumDays = 0;
    private const int MaximumDays = 36500;

    public static CalendarLeadExpiryPreference GetPreference()
    {
        var settings = LeadSetupSettingsService.Current;
        bool enabled = settings.ExpiryEnabled;
        int days = Math.Clamp(settings.ExpiryDays, MinimumDays, MaximumDays);
        return new CalendarLeadExpiryPreference(enabled, days);
    }

    public static Task SetEnabledAsync(bool enabled)
    {
        return LeadSetupSettingsService.SaveFieldAsync(nameof(Specter.Models.LeadSetupSettings.ExpiryEnabled), enabled);
    }

    public static Task SetDaysAsync(int days)
    {
        return LeadSetupSettingsService.SaveFieldAsync(nameof(Specter.Models.LeadSetupSettings.ExpiryDays),
            Math.Clamp(days, MinimumDays, MaximumDays));
    }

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
