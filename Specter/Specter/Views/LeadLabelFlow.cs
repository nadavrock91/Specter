using Specter.Models;
using Specter.Services;

namespace Specter.Views;

public readonly record struct LeadLabelChoice(bool Cancelled, LeadColorLabel? Label);

public static class LeadLabelFlow
{
    public static async Task<LeadColorLabel?> CreateAsync(
        Page page, LeadLabelService labels, StylePresetService styles, string username)
    {
        string? name = await page.DisplayPromptAsync(AppStrings.AddLabel, AppStrings.LabelName,
            AppStrings.Confirm, AppStrings.Cancel);
        if (name == null) return null;

        string? meaning = await page.DisplayPromptAsync(AppStrings.AddLabel, AppStrings.LabelMeaning,
            AppStrings.Confirm, AppStrings.Cancel);
        if (meaning == null) return null;

        var presets = await styles.GetPresetsAsync(username);
        var result = await StyleSelectionFlow.RunAsync(page, styles, username, presets,
            null, null, null, "#2A2A3E", "#FFFFFF");
        if (result == null) return null;

        var resolved = styles.Resolve(result.StylePresetId,
            result.CustomFillColor, result.CustomFontColor,
            await styles.GetPresetsAsync(username));
        var label = new LeadColorLabel
        {
            Username = username,
            Name = name,
            Meaning = meaning,
            FillColor = resolved?.FillColor ?? "#2A2A3E",
            FontColor = resolved?.FontColor ?? "#FFFFFF"
        };
        await labels.SaveAsync(label);
        return label;
    }

    public static async Task<LeadLabelChoice> PickAsync(
        Page page, LeadLabelService labels, StylePresetService styles,
        string username, bool includeNoLabel)
    {
        var available = await labels.GetAsync(username);
        string[] existing = available.Select(label => $"{label.Id} · {label.Name}").ToArray();
        string[] choices = includeNoLabel
            ? [AppStrings.NoLabel, .. existing, AppStrings.NewLabelOption]
            : [.. existing, AppStrings.NewLabelOption];
        string? choice = await page.DisplayActionSheet(
            available.Count == 0 ? AppStrings.NoLabels : AppStrings.SetLabel,
            AppStrings.Cancel, null, choices);
        if (choice == null || choice == AppStrings.Cancel)
            return new(true, null);
        if (choice == AppStrings.NewLabelOption)
        {
            var created = await CreateAsync(page, labels, styles, username);
            return created == null ? new(true, null) : new(false, created);
        }
        if (includeNoLabel && choice == AppStrings.NoLabel)
            return new(false, null);
        int index = Array.IndexOf(existing, choice);
        return index < 0 ? new(true, null) : new(false, available[index]);
    }
}
