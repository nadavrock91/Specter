using System.Globalization;
using Microsoft.Maui.Layouts;
using Specter.Models;
using Specter.Services;

namespace Specter.Views;

public sealed class LeadBoardCard : Frame
{
    public LeadBoardCard(Client client, IEnumerable<View> actionButtons)
    {
        var actions = new FlexLayout
        {
            Direction = FlexDirection.Row,
            Wrap = FlexWrap.Wrap,
            JustifyContent = FlexJustify.End,
            AlignItems = FlexAlignItems.Center
        };
        foreach (var button in actionButtons)
            actions.Children.Add(button);

        Content = new VerticalStackLayout
        {
            Spacing = 4,
            Children =
            {
                new Label
                {
                    Text = AppStrings.PrivacyMode
                        ? AppStrings.Mask(client.Name)
                        : client.Name,
                    TextColor = Colors.White,
                    FontSize = 14,
                    FontAttributes = FontAttributes.Bold,
                    MaxLines = 1,
                    LineBreakMode = LineBreakMode.TailTruncation
                },
                new Label
                {
                    Text = client.Title,
                    TextColor = Color.FromArgb("#CCCCCC"),
                    FontSize = 12,
                    MaxLines = 1,
                    LineBreakMode = LineBreakMode.TailTruncation
                },
                new Label
                {
                    Text = AppStrings.BoardLeadDetails(
                        client.ClosingChance,
                        client.ScheduledDate?.ToString(
                            "dd/MM/yyyy", CultureInfo.InvariantCulture) ?? AppStrings.NoDate),
                    TextColor = Color.FromArgb("#90CAF9"),
                    FontSize = 11
                },
                new Label
                {
                    Text = AppStrings.QueueLastCallAge(client.LastCalledDate.HasValue
                        ? Math.Max(0, (int)(DateTime.UtcNow - client.LastCalledDate.Value).TotalDays)
                        : null),
                    TextColor = Color.FromArgb("#AAAAAA"),
                    FontSize = 11
                },
                actions
            }
        };
        Padding = new Thickness(10, 8);
        BackgroundColor = Color.FromArgb("#2A2A3E");
        BorderColor = Color.FromArgb("#424242");
        CornerRadius = 8;
        HasShadow = false;
    }
}
