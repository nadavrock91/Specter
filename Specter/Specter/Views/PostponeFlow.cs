using Specter.Models;
using Specter.Services;

namespace Specter.Views;

public static class PostponeFlow
{
    public static async Task<bool> RunAsync(
        Page page,
        ClientDatabaseService db,
        Client client)
    {
        string yes = AppStrings.Yes;
        string no = AppStrings.No;
        string? called = await page.DisplayActionSheet(
            AppStrings.DidYouCall,
            AppStrings.Cancel,
            null,
            yes,
            no);
        if (called == null || called == AppStrings.Cancel)
            return false;

        if (called == yes)
        {
            client.CallAttemptCount += 1;
            client.CallAttemptCount = await db.LogCallAttemptAsync(
                client.Id, client.Username);
        }

        DateTime? newDate = await FollowUpDatePickerPage.PickAsync(
            page.Navigation,
            () => AppStrings.PickDate);
        if (newDate == null)
            return false;

        if (client.LookoutId.HasValue)
        {
            await db.RemoveClientFromLookoutAsync(
                client.Id, client.Username, newDate.Value);
            client.LookoutId = null;
            client.LookoutAddedAt = null;
            client.LookoutNote = "";
        }
        else if (client.IsExpired)
        {
            await db.RestoreExpiredClientAsync(
                client.Id, client.Username, newDate.Value);
            client.IsExpired = false;
            client.ExpiredAt = null;
        }
        else
        {
            client.ScheduledDate = newDate.Value.Date;
            await db.SaveClientAsync(client);
        }

        client.ScheduledDate = newDate.Value.Date;
        return true;
    }
}
