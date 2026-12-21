using Specter.Models;
using Specter.Services;

namespace Specter.Views;

public static class SaleTypeFlow
{
    public static async Task<SaleType?> CreateAsync(Page page, SalesService sales, string username)
    {
        string? name = await page.DisplayPromptAsync(AppStrings.NewSaleType, AppStrings.SaleTypeName,
            AppStrings.Ok, AppStrings.Cancel);
        return string.IsNullOrWhiteSpace(name) ? null : await sales.AddTypeAsync(username, name.Trim());
    }
}
