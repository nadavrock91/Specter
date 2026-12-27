using System.Globalization;
using Microsoft.Maui.Layouts;
using Specter.Models;
using Specter.Services;

namespace Specter.Views;

public sealed class LeadBoardCard : Frame
{
    public LeadBoardCard(Client client, IEnumerable<View> actionButtons, Func<Task>? afterMustCallChange = null,
        SalesGamePriority? salesGamePriority = null, bool showMustCallAges = false)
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

        var mustCall = new MustCallControl(client, afterMustCallChange)
        {
            HeightRequest = 28,
            HorizontalOptions = LayoutOptions.Start,
            VerticalOptions = LayoutOptions.Center,
            Margin = new Thickness(0, 2, 8, 2)
        };
        if (mustCall.Content is FlexLayout badgeAndStar)
        {
            badgeAndStar.Wrap = FlexWrap.NoWrap;
            badgeAndStar.AlignItems = FlexAlignItems.Center;
            badgeAndStar.HeightRequest = 28;
            foreach (var badge in badgeAndStar.Children.OfType<MustCallBadge>())
            {
                badge.HeightRequest = 28;
                badge.VerticalTextAlignment = TextAlignment.Center;
            }
        }
        var labelControl = new LeadLabelControl(client, afterMustCallChange)
        {
            HeightRequest = 28,
            HorizontalOptions = LayoutOptions.Start,
            VerticalOptions = LayoutOptions.Center,
            Margin = new Thickness(0, 2, 0, 2)
        };
        var statusControls = new FlexLayout
        {
            Direction = FlexDirection.Row,
            Wrap = FlexWrap.Wrap,
            JustifyContent = FlexJustify.Start,
            AlignItems = FlexAlignItems.Center,
            HorizontalOptions = LayoutOptions.Fill,
            MinimumHeightRequest = 32,
            Children = { mustCall, labelControl }
        };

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
                new LeadCardAgeInfo(client, showMustCallAges),
                statusControls,
                new AutoArchiveNote(client),
                actions
            }
        };
        if (salesGamePriority != null && Content is VerticalStackLayout content)
            content.Children.Insert(3, new SalesGamePriorityView(salesGamePriority));
        Padding = new Thickness(10, 8);
        BackgroundColor = Color.FromArgb("#2A2A3E");
        BorderColor = Color.FromArgb("#424242");
        CornerRadius = 8;
        HasShadow = false;
        MustCallVisuals.ApplyCard(this, client);
    }
}
