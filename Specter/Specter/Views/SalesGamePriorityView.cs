using Specter.Models;
using Specter.Services;

namespace Specter.Views;

public sealed class SalesGamePriorityView : Label
{
    public SalesGamePriorityView(SalesGamePriority priority)
    {
        TextColor = Color.FromArgb("#FFD54F");
        FontSize = 11;
        LineBreakMode = LineBreakMode.WordWrap;
        Text = AppStrings.SalesGameLeadScore(priority.Score, priority.Reason);
    }
}
