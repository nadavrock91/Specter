using Specter.Models;
using Specter.Services;

namespace Specter.Views;

public sealed class LeadCardAgeInfo : Label
{
    public LeadCardAgeInfo(Client client)
    {
        Text = AppStrings.LeadCardAges(
            ClientDatabaseService.GetLeadAging(client).DaysSinceCall,
            ClientDatabaseService.GetLocalCalendarDaysSince(client.CreatedAt));
        TextColor = Color.FromArgb("#AAAAAA");
        FontSize = 11;
        LineBreakMode = LineBreakMode.WordWrap;
    }
}
