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

        DateTime? newDate = await FollowUpDatePickerPage.PickAsync(
            page.Navigation,
            () => AppStrings.PickDate);
        if (newDate == null)
            return false;

        await db.PostponeLeadsAsync(
        [
            new PostponeLeadChange(client, called == yes, newDate.Value)
        ]);
        return true;
    }
}
