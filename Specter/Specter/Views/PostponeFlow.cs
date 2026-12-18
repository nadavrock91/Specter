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
        DiagnosticLog.Write($"Postpone start page={DiagnosticLog.PageName(page)} leadId={client.Id}");
        string yes = AppStrings.Yes;
        string no = AppStrings.No;
        string? called = await page.DisplayActionSheet(
            AppStrings.DidYouCall,
            AppStrings.Cancel,
            null,
            yes,
            no);
        DiagnosticLog.Write($"Postpone call prompt closed leadId={client.Id} canceled={called == null || called == AppStrings.Cancel} called={called == yes}");
        if (called == null || called == AppStrings.Cancel)
            return false;

        DiagnosticLog.Write($"Postpone picker opening leadId={client.Id}");
        DateTime? newDate = await FollowUpDatePickerPage.PickAsync(
            page.Navigation,
            () => AppStrings.PickDate);
        DiagnosticLog.Write($"Postpone picker returned leadId={client.Id} canceled={newDate == null}");
        if (newDate == null)
            return false;

        DiagnosticLog.Write($"Postpone date save start leadId={client.Id}");
        await db.PostponeLeadsAsync(
        [
            new PostponeLeadChange(client, called == yes, newDate.Value)
        ]);
        DiagnosticLog.Write($"Postpone date saved leadId={client.Id}");
        return true;
    }
}
