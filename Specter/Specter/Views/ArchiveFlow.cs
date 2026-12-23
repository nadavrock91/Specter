using Specter.Models;
using Specter.Services;

namespace Specter.Views;

public static class ArchiveFlow
{
    public sealed record OutcomeChoice(string Outcome, string Conducts, SaleSelectionResult? SaleSelection);

    public static Task<int> ArchiveAutoNoContactAsync(
        ClientDatabaseService db, string username, IEnumerable<int> clientIds) =>
        db.ArchiveReviewedAutoArchiveLeadsAsync(username, clientIds);

    public static async Task<bool> RunAsync(
        Page page,
        ClientDatabaseService db,
        Client client)
    {
        var choice = await ChooseOutcomeAsync(page, db, client);
        if (choice == null) return false;
        await db.ArchiveLeadsAsync(
        [
            new ArchiveLeadChange(client, false, choice.Outcome, choice.Conducts,
                choice.SaleSelection?.TypeIds, choice.SaleSelection?.ConductIds)
        ]);
        return true;
    }

    public static async Task<OutcomeChoice?> ChooseOutcomeAsync(Page page,
        ClientDatabaseService db, Client client, string? title = null)
    {
        string? outcomeDisplay = await page.DisplayActionSheet(
            title ?? AppStrings.Archive,
            AppStrings.Cancel,
            null,
            AppStrings.ArchiveOutcomeSold,
            AppStrings.ArchiveOutcomeNotSold,
            AppStrings.ArchiveOutcomeNotALead,
            AppStrings.ArchiveOutcomeSoldByAnother);
        if (outcomeDisplay == null || outcomeDisplay == AppStrings.Cancel)
            return null;

        string outcome = AppStrings.GetArchiveOutcomeValue(outcomeDisplay);

        string conducts = "";
        SaleSelectionResult? selection = null;
        if (outcome == ArchiveOutcomeValues.Sold)
        {
            var promptPage = new ConductsPromptPage(db, client.Username);
            await DiagnosticNavigation.PushAsync(page.Navigation, promptPage);
            selection = await promptPage.WaitForResultAsync();
            if (selection == null) return null;
            var names = await new SalesService(db).GetConductsAsync(client.Username);
            conducts = string.Join(", ", names.Where(x => selection.ConductIds.Contains(x.Id)).Select(x => x.Name));
        }

        return new OutcomeChoice(outcome, conducts, selection);
    }
}
