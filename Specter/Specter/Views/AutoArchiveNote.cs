using Specter.Models;
using Specter.Services;

namespace Specter.Views;

public sealed class AutoArchiveNote : Label
{
    public AutoArchiveNote(Client client)
    {
        int? remaining = LeadAutoArchiveService.GetRemainingDays(client);
        IsVisible = remaining.HasValue && !client.IsArchived;
        Text = remaining.HasValue ? AppStrings.AutoArchiveInDays(remaining.Value) : "";
        TextColor = Color.FromArgb("#90CAF9");
        FontSize = 11;
    }
}
