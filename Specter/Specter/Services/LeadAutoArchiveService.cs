using Specter.Models;

namespace Specter.Services;

public sealed record LeadAutoArchivePreference(bool EnabledForNewLeads, int DefaultDays)
{
    public static LeadAutoArchivePreference Default { get; } = new(false, 30);
}

public readonly record struct LeadAutoArchiveStatus(
    bool IsEnabled, bool IsScheduledAhead, bool IsDue, int? RemainingDays);

public static class LeadAutoArchiveService
{
    public static LeadAutoArchivePreference GetPreference()
    {
        var settings = LeadSetupSettingsService.Current;
        return new(settings.AutoArchiveNewLeads, settings.AutoArchiveDefaultDays);
    }

    public static Task SetEnabledForNewLeadsAsync(bool enabled)
    {
        return LeadSetupSettingsService.SaveFieldAsync(nameof(LeadSetupSettings.AutoArchiveNewLeads), enabled);
    }

    public static Task SetDefaultDaysAsync(int days)
    {
        return LeadSetupSettingsService.SaveFieldAsync(nameof(LeadSetupSettings.AutoArchiveDefaultDays), days);
    }

    public static int GetDays(Client client, LeadAutoArchivePreference preference) =>
        GetDays(client.AutoArchiveDays, preference);

    public static int GetDays(int? overrideDays, LeadAutoArchivePreference preference) =>
        overrideDays ?? preference.DefaultDays;

    public static LeadAutoArchiveStatus GetStatus(Client client,
        LeadAutoArchivePreference? preference = null, DateTime? localToday = null,
        bool assumeEnabled = false)
    {
        if ((!client.AutoArchiveEnabled && !assumeEnabled) || client.IsArchived || client.IsMustCall || client.LookoutId != null)
            return new(false, false, false, null);
        DateTime today = (localToday ?? DateTime.Today).Date;
        if (client.ScheduledDate?.Date > today)
            return new(true, true, false, null);

        // All three dates are compared as local calendar dates. A scheduled date
        // that has arrived restarts the countdown even when the last call was older.
        int age = int.MaxValue;
        if (client.LastCalledDate.HasValue)
            age = Math.Min(age, ClientDatabaseService.GetLocalCalendarDaysSince(
                client.LastCalledDate.Value, today));
        if (client.AutoArchiveResetAt.HasValue)
            age = Math.Min(age, ClientDatabaseService.GetLocalCalendarDaysSince(
                client.AutoArchiveResetAt.Value, today));
        if (client.ScheduledDate.HasValue)
            age = Math.Min(age, (today - client.ScheduledDate.Value.Date).Days);

        int remaining = Math.Max(0, GetDays(client, preference ?? GetPreference()) - age);
        return new(true, false, remaining == 0, remaining);
    }
}
