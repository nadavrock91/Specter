using Specter.Models;
using Specter.Services;

namespace Specter.Views;

public sealed record StyleSelectionResult(
    int? StylePresetId,
    string? CustomFillColor,
    string? CustomFontColor);

public static class StyleSelectionFlow
{
    public static async Task<StyleSelectionResult?> RunAsync(
        Page page,
        StylePresetService stylePresets,
        string username,
        IReadOnlyList<StylePreset> presets,
        int? currentPresetId,
        string? currentFillColor,
        string? currentFontColor,
        string defaultFillColor,
        string defaultFontColor)
    {
        string? choice = await page.DisplayActionSheet(
            AppStrings.ColorOptions,
            AppStrings.Cancel,
            null,
            AppStrings.UseStylePreset,
            AppStrings.CustomColors,
            AppStrings.ResetToDefault);

        if (choice == AppStrings.UseStylePreset)
        {
            if (presets.Count == 0)
            {
                await page.DisplayAlert(
                    AppStrings.StylePresetsHeading,
                    AppStrings.NoStylePresets,
                    AppStrings.Ok);
                return null;
            }

            var picker = new StylePresetPickerPage(presets);
            await DiagnosticNavigation.PushAsync(page.Navigation, picker);
            var preset = await picker.GetResultAsync();
            return preset == null
                ? null
                : new StyleSelectionResult(preset.Id, null, null);
        }

        if (choice == AppStrings.CustomColors)
        {
            var current = stylePresets.Resolve(
                currentPresetId, currentFillColor, currentFontColor, presets);
            var colorPage = new ColorSelectionPage(
                current?.FillColor ?? defaultFillColor,
                current?.FontColor ?? defaultFontColor,
                allowSaveAsPreset: true);
            await DiagnosticNavigation.PushAsync(page.Navigation, colorPage);
            var colors = await colorPage.GetResultAsync();
            if (colors == null) return null;

            if (colors.SaveAsPreset)
            {
                var preset = await stylePresets.AddPresetAsync(
                    username,
                    colors.PresetName,
                    colors.FillColor,
                    colors.FontColor);
                return new StyleSelectionResult(preset.Id, null, null);
            }

            return new StyleSelectionResult(null, colors.FillColor, colors.FontColor);
        }

        return choice == AppStrings.ResetToDefault
            ? new StyleSelectionResult(null, null, null)
            : null;
    }
}
