using Specter.Models;
using Specter.Services;

namespace Specter.Views;

public sealed class AutoArchiveNote : Label
{
    public AutoArchiveNote(Client client)
    {
        var status = LeadAutoArchiveService.GetStatus(client);
        IsVisible = status.IsEnabled || client.IsMustCall;
        Text = client.IsMustCall ? AppStrings.AutoArchivePausedMustCall
            : status.IsScheduledAhead ? AppStrings.AutoArchiveScheduledAhead
            : status.IsDue ? AppStrings.AutoArchiveWaitingForReview
            : status.RemainingDays.HasValue
                ? AppStrings.AutoArchiveInDays(status.RemainingDays.Value) : "";
        TextColor = Color.FromArgb("#90CAF9");
        FontSize = 11;
    }
}
