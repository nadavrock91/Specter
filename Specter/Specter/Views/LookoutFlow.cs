using Specter.Models;
using Specter.Services;

namespace Specter.Views;

public static class LookoutFlow
{
    public static async Task<bool> RunAsync(
        Page page,
        ClientDatabaseService db,
        Client client,
        int? excludedLookoutId = null)
    {
        var lookouts = (await db.GetLookoutsAsync(client.Username))
            .Where(lookout => lookout.Id != excludedLookoutId)
            .ToList();
        string[] existingOptions = lookouts
            .Select((lookout, index) => $"{index + 1}. {lookout.Name}")
            .ToArray();
        string[] options = existingOptions
            .Append(AppStrings.NewLookout)
            .ToArray();
        string? choice = await page.DisplayActionSheet(
            AppStrings.ChooseLookout,
            AppStrings.Cancel,
            null,
            options);
        if (choice == null || choice == AppStrings.Cancel)
            return false;

        Lookout? lookout;
        if (choice == AppStrings.NewLookout)
        {
            lookout = await CreateAsync(page, db, client.Username);
            if (lookout == null) return false;
        }
        else
        {
            int selectedIndex = Array.IndexOf(existingOptions, choice);
            if (selectedIndex < 0) return false;
            lookout = lookouts[selectedIndex];
        }

        string? note = await page.DisplayPromptAsync(
            AppStrings.LookoutNoteTitle,
            AppStrings.LookoutNotePrompt,
            AppStrings.Save,
            AppStrings.Cancel,
            placeholder: AppStrings.LookoutNotePlaceholder,
            initialValue: client.LookoutNote);
        if (note == null) return false;

        bool moved = await db.PutClientInLookoutAsync(
            client.Id,
            client.Username,
            lookout.Id,
            note);
        if (!moved) return false;

        client.LookoutId = lookout.Id;
        client.LookoutAddedAt = DateTime.UtcNow;
        client.LookoutNote = note;
        client.ScheduledDate = null;
        client.IsExpired = false;
        client.ExpiredAt = null;
        return true;
    }

    public static async Task<Lookout?> CreateAsync(
        Page page,
        ClientDatabaseService db,
        string username)
    {
        string? name = await page.DisplayPromptAsync(
            AppStrings.NewLookoutTitle,
            AppStrings.LookoutNamePrompt,
            AppStrings.Save,
            AppStrings.Cancel,
            placeholder: AppStrings.LookoutNamePlaceholder);
        if (string.IsNullOrWhiteSpace(name)) return null;

        string? description = await page.DisplayPromptAsync(
            AppStrings.LookoutDescriptionTitle,
            AppStrings.LookoutDescriptionPrompt,
            AppStrings.Save,
            AppStrings.Cancel,
            placeholder: AppStrings.LookoutDescriptionPlaceholder);
        if (description == null) return null;

        return await db.AddLookoutAsync(
            username,
            name,
            description);
    }
}
