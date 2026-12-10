using Specter.Models;
using Specter.Services;

namespace Specter.Views;

public static class CategoryCreationFlow
{
    public static async Task<ClientCategory?> RunAsync(
        Page page,
        ClientDatabaseService clientDb,
        string username)
    {
        string? name = await page.DisplayPromptAsync(
            AppStrings.AddCategory,
            AppStrings.CategoryName,
            AppStrings.Save,
            AppStrings.Cancel);
        if (string.IsNullOrWhiteSpace(name)) return null;
        return await clientDb.AddCategoryAsync(username, name);
    }
}
