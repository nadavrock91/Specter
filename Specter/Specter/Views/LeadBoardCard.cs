using System.Globalization;
using Microsoft.Maui.ApplicationModel.DataTransfer;
using Microsoft.Maui.Layouts;
using Specter.Models;
using Specter.Services;

namespace Specter.Views;

public sealed class LeadBoardCard : Frame
{
    public LeadBoardCard(Client client, IEnumerable<View> actionButtons, Func<Task>? afterMustCallChange = null,
        SalesGamePriority? salesGamePriority = null, bool showMustCallAges = false,
        Func<Task>? editAction = null)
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
        if (editAction != null)
        {
            var edit = new Button
            {
                Text = AppStrings.Edit,
                Style = (Style)Application.Current!.Resources["LeadCardEditButtonStyle"],
                Margin = new Thickness(2)
            };
            edit.Clicked += async (_, _) => await editAction();
            actions.Children.Add(edit);
        }

        var phoneRow = new FlexLayout
        {
            Direction = FlexDirection.Row,
            Wrap = FlexWrap.Wrap,
            AlignItems = FlexAlignItems.Center,
            HorizontalOptions = LayoutOptions.Fill,
            IsVisible = !string.IsNullOrEmpty(client.PhoneNumber)
        };
        if (phoneRow.IsVisible)
        {
            var phone = new Label
            {
                Text = LeadPhoneDisplay.Format(client.PhoneNumber, AppStrings.PrivacyMode),
                Style = (Style)Application.Current!.Resources["LeadCardPhoneStyle"],
                Margin = new Thickness(0, 0, 8, 0)
            };
            phoneRow.Children.Add(AppLayout.KeepLeftToRight(phone));
            var copied = new Label
            {
                Text = AppStrings.LeadPhoneCopied,
                Style = (Style)Application.Current!.Resources["LeadCardCopiedStyle"],
                IsVisible = false,
                Margin = new Thickness(8, 0, 0, 0)
            };
            var copy = new Button
            {
                Text = AppStrings.LeadPhoneCopy,
                Style = (Style)Application.Current!.Resources["LeadCardCopyButtonStyle"]
            };
            var copyVersion = 0;
            copy.Clicked += async (_, _) =>
            {
                await Clipboard.Default.SetTextAsync(client.PhoneNumber);
                copied.IsVisible = true;
                var version = ++copyVersion;
                await Task.Delay(1500);
                if (version == copyVersion) copied.IsVisible = false;
            };
            phoneRow.Children.Add(copy);
            phoneRow.Children.Add(copied);
        }

        var mustCall = new MustCallControl(client, afterMustCallChange)
        {
            HorizontalOptions = LayoutOptions.Start,
            VerticalOptions = LayoutOptions.Start,
            Margin = new Thickness(0, 2, 8, 2)
        };
        if (mustCall.Content is FlexLayout badgeAndStar)
        {
            badgeAndStar.Wrap = FlexWrap.NoWrap;
            badgeAndStar.AlignItems = FlexAlignItems.Stretch;
            foreach (var badge in badgeAndStar.Children.OfType<MustCallBadge>())
                badge.VerticalTextAlignment = TextAlignment.Center;
        }
        var labelControl = new LeadLabelControl(client, afterMustCallChange)
        {
            HorizontalOptions = LayoutOptions.Start,
            VerticalOptions = LayoutOptions.Start,
            Margin = new Thickness(0, 2, 0, 2)
        };
        var statusControls = new FlexLayout
        {
            Direction = FlexDirection.Row,
            Wrap = FlexWrap.Wrap,
            JustifyContent = FlexJustify.Start,
            AlignItems = FlexAlignItems.Center,
            HorizontalOptions = LayoutOptions.Fill,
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
                phoneRow,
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
            content.Children.Insert(4, new SalesGamePriorityView(salesGamePriority));
        Padding = new Thickness(10, 8);
        BackgroundColor = Color.FromArgb("#2A2A3E");
        BorderColor = Color.FromArgb("#424242");
        CornerRadius = 8;
        HasShadow = false;
        MustCallVisuals.ApplyCard(this, client);
    }
}
