using System.Globalization;
using Microsoft.Maui.Layouts;
using Specter.Models;
using Specter.Services;

namespace Specter.Views;

public sealed class LeadBoardCard : Frame
{
    public LeadBoardCard(Client client, IEnumerable<View> actionButtons, Func<Task>? afterMustCallChange = null,
        SalesGamePriority? salesGamePriority = null, bool compact = false)
    {
        var actions = new FlexLayout
        {
            Direction = FlexDirection.Row,
            Wrap = FlexWrap.Wrap,
            JustifyContent = FlexJustify.Start,
            AlignItems = FlexAlignItems.Center,
            HorizontalOptions = LayoutOptions.Fill
        };
        foreach (var button in actionButtons)
        {
            button.Margin = new Thickness(2);
            button.HorizontalOptions = LayoutOptions.Start;
            if (button is Button actionButton)
            {
                actionButton.FontSize = 10;
                actionButton.HeightRequest = 28;
                actionButton.Padding = new Thickness(6, 0);
                actionButton.MaximumWidthRequest = 210;
            }
            actions.Children.Add(button);
        }

        if (compact)
        {
            Content = new VerticalStackLayout
            {
                Spacing = 2,
                Children =
                {
                    new Label
                    {
                        Text = AppStrings.PrivacyMode ? AppStrings.Mask(client.Name) : client.Name,
                        TextColor = Colors.White, FontSize = 13,
                        FontAttributes = FontAttributes.Bold, MaxLines = 1,
                        LineBreakMode = LineBreakMode.TailTruncation
                    },
                    new Label
                    {
                        Text = client.Notes, TextColor = Color.FromArgb("#CCCCCC"),
                        FontSize = 11, MaxLines = 1,
                        LineBreakMode = LineBreakMode.TailTruncation,
                        IsVisible = !string.IsNullOrWhiteSpace(client.Notes)
                    },
                    new FlexLayout
                    {
                        Direction = FlexDirection.Row, Wrap = FlexWrap.Wrap,
                        AlignItems = FlexAlignItems.Center,
                        Children =
                        {
                            new MustCallControl(client, afterMustCallChange),
                            new LeadLabelControl(client, afterMustCallChange)
                        }
                    },
                    actions
                }
            };
            Padding = new Thickness(8, 5);
        }
        else
        {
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
                    new LeadCardAgeInfo(client),
                    new MustCallControl(client, afterMustCallChange),
                    new LeadLabelControl(client, afterMustCallChange),
                    new AutoArchiveNote(client),
                    actions
                }
            };
            if (salesGamePriority != null && Content is VerticalStackLayout content)
                content.Children.Insert(4, new SalesGamePriorityView(salesGamePriority));
            Padding = new Thickness(10, 8);
        }
        BackgroundColor = Color.FromArgb("#2A2A3E");
        BorderColor = Color.FromArgb("#424242");
        CornerRadius = 8;
        HasShadow = false;
        MustCallVisuals.ApplyCard(this, client);
    }
}
