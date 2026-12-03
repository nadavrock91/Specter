using Specter.Models;
using Specter.Services;

namespace Specter.Views;

public static class ArchiveFlow
{
    public static async Task<bool> RunAsync(
        Page page,
        ClientDatabaseService db,
        Client client)
    {
        string? outcome = await page.DisplayActionSheet(
            AppStrings.Archive,
            AppStrings.Cancel,
            null,
            AppStrings.ArchiveOutcomeSold,
            AppStrings.ArchiveOutcomeNotSold,
            AppStrings.ArchiveOutcomeNotALead,
            AppStrings.ArchiveOutcomeSoldByAnother);
        if (outcome == null || outcome == AppStrings.Cancel)
            return false;

        string? conducts = null;
        if (outcome == AppStrings.ArchiveOutcomeSold)
        {
            var promptPage = new ConductsPromptPage("");
            await page.Navigation.PushAsync(promptPage);
            conducts = await promptPage.WaitForResultAsync();
        }

        await db.ArchiveClientAsync(client.Id, client.Username, outcome);
        if (!string.IsNullOrWhiteSpace(conducts))
            await db.UpdateSaleConductsAsync(client.Id, client.Username, conducts.Trim());

        return true;
    }
}
