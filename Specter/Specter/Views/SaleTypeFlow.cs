using System.Globalization;
using Specter.Models;
using Specter.Services;

namespace Specter.Views;

public static class SaleTypeFlow
{
    public static async Task<SaleType?> CreateAsync(Page page, SalesService sales, string username)
    {
        string? name = await page.DisplayPromptAsync(AppStrings.NewSaleType, AppStrings.SaleTypeName,
            AppStrings.Ok, AppStrings.Cancel);
        if (string.IsNullOrWhiteSpace(name)) return null;
        var settings = await PromptCommissionAsync(page, null);
        return settings.HasValue
            ? await sales.AddTypeAsync(username, name.Trim(), settings.Value.Amount, settings.Value.Basis)
            : null;
    }

    public static async Task<bool> EditCommissionAsync(Page page, SalesService sales, SaleType type)
    {
        var settings = await PromptCommissionAsync(page, type);
        if (!settings.HasValue) return false;
        await sales.UpdateTypeCommissionAsync(type, settings.Value.Amount, settings.Value.Basis);
        return true;
    }

    private static async Task<(decimal? Amount, string Basis)?> PromptCommissionAsync(
        Page page, SaleType? type)
    {
        decimal? amount;
        while (true)
        {
            string? input = await page.DisplayPromptAsync(AppStrings.SaleTypeAmountTitle,
                AppStrings.SaleTypeAmountPrompt, AppStrings.Ok, AppStrings.Cancel,
                initialValue: type?.CommissionAmount?.ToString(CultureInfo.CurrentCulture) ?? "",
                keyboard: Keyboard.Numeric);
            if (input == null) return null;
            if (string.IsNullOrWhiteSpace(input)) { amount = null; break; }
            if (decimal.TryParse(input, NumberStyles.Number, CultureInfo.CurrentCulture, out decimal parsed) ||
                decimal.TryParse(input, NumberStyles.Number, CultureInfo.InvariantCulture, out parsed))
            { amount = parsed; break; }
            await page.DisplayAlert(AppStrings.SaleTypeAmountTitle,
                AppStrings.SaleTypeAmountInvalid, AppStrings.Ok);
        }
        string keepBasis = AppStrings.SaleTypeKeepBasis(
            type?.PaymentBasis ?? SaleTypePaymentBasis.OnConnection);
        string? selected = await page.DisplayActionSheet(AppStrings.SaleTypePaymentBasis,
            keepBasis, null, AppStrings.SaleTypePaidOnConnection, AppStrings.SaleTypePaidOnSale);
        if (selected == null || selected == keepBasis)
            return (amount, type?.PaymentBasis ?? SaleTypePaymentBasis.OnConnection);
        return (amount, selected == AppStrings.SaleTypePaidOnSale
            ? SaleTypePaymentBasis.OnSale : SaleTypePaymentBasis.OnConnection);
    }
}
