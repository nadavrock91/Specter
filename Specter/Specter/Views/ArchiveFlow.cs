using Specter.Models;
using Specter.Services;

namespace Specter.Views;

public static class ArchiveFlow
{
    public static Task<int> ArchiveAutoNoContactAsync(
        ClientDatabaseService db, string username, IEnumerable<int> clientIds) =>
        db.ArchiveReviewedAutoArchiveLeadsAsync(username, clientIds);

    public static async Task<bool> RunAsync(
        Page page,
        ClientDatabaseService db,
        Client client)
    {
        string? outcomeDisplay = await page.DisplayActionSheet(
            AppStrings.Archive,
            AppStrings.Cancel,
            null,
            AppStrings.ArchiveOutcomeSold,
            AppStrings.ArchiveOutcomeNotSold,
            AppStrings.ArchiveOutcomeNotALead,
            AppStrings.ArchiveOutcomeSoldByAnother);
        if (outcomeDisplay == null || outcomeDisplay == AppStrings.Cancel)
            return false;

        string outcome = AppStrings.GetArchiveOutcomeValue(outcomeDisplay);

        string conducts = "";
        SaleSelectionResult? selection = null;
        if (outcome == ArchiveOutcomeValues.Sold)
        {
            var promptPage = new ConductsPromptPage(db, client.Username);
            await DiagnosticNavigation.PushAsync(page.Navigation, promptPage);
            selection = await promptPage.WaitForResultAsync();
            if (selection == null) return false;
            var names = await new SalesService(db).GetConductsAsync(client.Username);
            conducts = string.Join(", ", names.Where(x => selection.ConductIds.Contains(x.Id)).Select(x => x.Name));
        }

        await db.ArchiveLeadsAsync(
        [
            new ArchiveLeadChange(client, false, outcome, conducts,
                selection?.TypeIds, selection?.ConductIds)
        ]);

        return true;
    }
}
