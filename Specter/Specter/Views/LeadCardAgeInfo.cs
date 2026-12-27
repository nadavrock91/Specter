using Specter.Models;
using Specter.Services;

namespace Specter.Views;

public sealed class LeadCardAgeInfo : Label
{
    public LeadCardAgeInfo(Client client, bool showMustCallAges = false)
    {
        if (showMustCallAges)
            Style = (Style)Application.Current!.Resources["PointBreakdownMutedStyle"];
        else
        {
            TextColor = Color.FromArgb("#AAAAAA");
            FontSize = 11;
            LineBreakMode = LineBreakMode.WordWrap;
        }
        Text = showMustCallAges
            ? AppStrings.MustCallCardAges(MustCallLeadOrder.FlaggedDays(client),
                MustCallLeadOrder.LastCallDays(client))
            : AppStrings.LeadCardAges(
                ClientDatabaseService.GetLeadAging(client).DaysSinceCall,
                ClientDatabaseService.GetLocalCalendarDaysSince(client.CreatedAt));
    }
}
