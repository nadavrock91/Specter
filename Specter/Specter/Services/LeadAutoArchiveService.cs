using Microsoft.Maui.Storage;
using Specter.Models;

namespace Specter.Services;

public sealed record LeadAutoArchivePreference(bool EnabledForNewLeads, int DefaultDays)
{
    public static LeadAutoArchivePreference Default { get; } = new(false, 30);
}

public static class LeadAutoArchiveService
{
    private const string EnabledKey = "lead_auto_archive_new_enabled";
    private const string DaysKey = "lead_auto_archive_default_days";

    public static LeadAutoArchivePreference GetPreference() => new(
        Preferences.Get(EnabledKey, LeadAutoArchivePreference.Default.EnabledForNewLeads),
        Preferences.Get(DaysKey, LeadAutoArchivePreference.Default.DefaultDays));

    public static void SetEnabledForNewLeads(bool enabled) => Preferences.Set(EnabledKey, enabled);

    public static void SetDefaultDays(int days) => Preferences.Set(DaysKey, days);

    public static int GetDays(Client client, LeadAutoArchivePreference preference) =>
        GetDays(client.AutoArchiveDays, preference);

    public static int GetDays(int? overrideDays, LeadAutoArchivePreference preference) =>
        overrideDays ?? preference.DefaultDays;

    public static int? GetRemainingDays(Client client, DateTime? localToday = null)
    {
        if (!client.AutoArchiveEnabled) return null;
        int? age = ClientDatabaseService.GetLeadAging(
            client, localToday, client.AutoArchiveResetAt).DaysSinceCall;
        return Math.Max(0, GetDays(client, GetPreference()) - (age ?? int.MaxValue));
    }
}
