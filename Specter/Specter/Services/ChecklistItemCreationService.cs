using Specter.Models;

namespace Specter.Services;

public sealed class ChecklistItemCreationService(
    ClientDatabaseService database, PointsService points)
{
    public static bool OffersPoints(LeadSetupSettings? settings) =>
        settings?.AskPointsWhenCreatingChecklistItems ?? true;

    public async Task<bool> OffersPointsAsync(string username)
    {
        var connection = await database.GetConnectionAsync();
        return OffersPoints(await connection.FindAsync<LeadSetupSettings>(username));
    }

    public async Task<int> CreateAsync(string username, string section, string text,
        string itemType, int? pointsValue, bool doNotAskAgain)
    {
        var connection = await database.GetConnectionAsync();
        var settings = await connection.FindAsync<LeadSetupSettings>(username);
        bool offersPoints = OffersPoints(settings);
        int itemId = await database.AddShiftChecklistItemAsync(username, section, text, itemType);
        if (offersPoints && pointsValue.HasValue)
            await points.SetChecklistItemPointsAsync(database, username, itemId, pointsValue);
        if (offersPoints && doNotAskAgain)
        {
            settings ??= new LeadSetupSettings { Username = username };
            settings.AskPointsWhenCreatingChecklistItems = false;
            await connection.InsertOrReplaceAsync(settings);
            await LeadSetupSettingsService.ReloadAsync();
        }
        return itemId;
    }
}
