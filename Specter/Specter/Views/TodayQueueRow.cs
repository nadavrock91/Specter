using Specter.Models;
using Specter.Services;

namespace Specter.Views;

public sealed class TodayQueueRow : ContentView
{
    public Frame Card { get; }
    private readonly List<Button> _actionButtons = new();
    private bool _isActionRunning;

    public TodayQueueRow(
        Client client,
        Func<Task> logCall,
        Func<Task> postpone,
        Func<Task> archive,
        Func<Task>? afterMustCallChange = null,
        SalesGamePriority? salesGamePriority = null)
    {
        DateTime scheduledDate = client.ScheduledDate!.Value.Date;
        int daysOverdue = Math.Max(0, (DateTime.Today - scheduledDate).Days);
        int? daysSinceLastCall = ClientDatabaseService
            .GetLeadAging(client)
            .DaysSinceCall;

        var grid = new Grid
        {
            ColumnSpacing = 8,
            ColumnDefinitions =
            {
                new ColumnDefinition(new GridLength(120)),
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Auto),
                new ColumnDefinition(GridLength.Auto),
                new ColumnDefinition(GridLength.Auto),
                new ColumnDefinition(GridLength.Auto)
            }
        };
        grid.Add(new VerticalStackLayout
        {
            Spacing = 2,
            Children =
            {
                CreateTextLabel(
                    AppStrings.PrivacyMode ? AppStrings.Mask(client.Name) : client.Name,
                    Colors.White,
                    FontAttributes.Bold),
                new MustCallControl(client, afterMustCallChange),
                new LeadLabelControl(client, afterMustCallChange)
            }
        }, 0, 0);
        if (salesGamePriority != null && grid.Children.FirstOrDefault() is VerticalStackLayout leadInfo)
            leadInfo.Children.Add(new SalesGamePriorityView(salesGamePriority));
        grid.Add(CreateTextLabel(
            client.Title,
            Color.FromArgb("#CCCCCC"),
            lineBreakMode: LineBreakMode.TailTruncation), 1, 0);
        grid.Add(CreateTextLabel(
            AppStrings.QueueClosingChance(client.ClosingChance),
            Color.FromArgb("#90CAF9")), 2, 0);
        grid.Add(CreateTextLabel(
            daysOverdue == 0
                ? AppStrings.Today
                : AppStrings.QueueDaysOverdue(daysOverdue),
            daysOverdue == 0
                ? Color.FromArgb("#4CAF50")
                : Color.FromArgb("#FF7043")), 3, 0);
        grid.Add(CreateTextLabel(
            AppStrings.QueueLastCallAge(daysSinceLastCall),
            Color.FromArgb("#AAAAAA")), 4, 0);

        var logCallButton = CreateActionButton(AppStrings.LogCall, "#2E7D32");
        logCallButton.Clicked += async (_, _) => await RunActionAsync(logCall);
        var postponeButton = CreateActionButton(AppStrings.Postpone, "#1565C0");
        postponeButton.Clicked += async (_, _) => await RunActionAsync(postpone);
        var archiveButton = CreateActionButton(AppStrings.Archive, "#424242");
        archiveButton.Clicked += async (_, _) => await RunActionAsync(archive);
        grid.Add(new HorizontalStackLayout
        {
            Spacing = 4,
            VerticalOptions = LayoutOptions.Center,
            Children = { logCallButton, postponeButton, archiveButton }
        }, 5, 0);

        var frame = new Frame
        {
            BackgroundColor = Color.FromArgb("#2A2A3E"),
            BorderColor = Color.FromArgb("#424242"),
            CornerRadius = 6,
            Padding = new Thickness(8, 4),
            HasShadow = false,
            Content = grid
        };
        MustCallVisuals.ApplyCard(frame, client);
        Card = frame;
        Content = frame;
    }

    private async Task RunActionAsync(Func<Task> action)
    {
        if (_isActionRunning) return;
        _isActionRunning = true;
        SetButtonsEnabled(false);
        try
        {
            await action();
        }
        finally
        {
            SetButtonsEnabled(true);
            _isActionRunning = false;
        }
    }

    private void SetButtonsEnabled(bool enabled)
    {
        foreach (var button in _actionButtons)
            button.IsEnabled = enabled;
    }

    private Button CreateActionButton(string text, string backgroundColor)
    {
        var button = new Button
        {
            Text = text,
            FontSize = 9,
            HeightRequest = 26,
            Padding = new Thickness(6, 0),
            BackgroundColor = Color.FromArgb(backgroundColor),
            TextColor = Colors.White,
            CornerRadius = 5
        };
        _actionButtons.Add(button);
        return button;
    }

    private static Label CreateTextLabel(
        string text,
        Color color,
        FontAttributes fontAttributes = FontAttributes.None,
        LineBreakMode lineBreakMode = LineBreakMode.NoWrap) => new()
    {
        Text = text,
        TextColor = color,
        FontSize = 11,
        FontAttributes = fontAttributes,
        MaxLines = 1,
        LineBreakMode = lineBreakMode,
        VerticalTextAlignment = TextAlignment.Center
    };
}
