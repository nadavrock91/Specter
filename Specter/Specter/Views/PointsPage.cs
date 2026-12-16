using Specter.Models;
using Specter.Services;

namespace Specter.Views;

public sealed class PointsPage : LocalizedContentPage
{
    private enum ChartRange { ThirtyDays, NinetyDays, TwelveMonths }

    private readonly ClientDatabaseService _clientDb;
    private readonly PointsService _points;
    private readonly string _username;
    private readonly Label _chartHeading;
    private readonly Button _thirtyDaysButton;
    private readonly Button _ninetyDaysButton;
    private readonly Button _twelveMonthsButton;
    private readonly PointsChart _chart;
    private readonly Label _monthlyHeading;
    private readonly VerticalStackLayout _monthlyTable;
    private readonly Label _scoringHeading;
    private readonly Button _newVersionButton;
    private readonly VerticalStackLayout _versionList;
    private ChartRange _range = ChartRange.ThirtyDays;
    private IReadOnlyList<DailyPointTotal> _chartData = [];
    private IReadOnlyList<MonthlyPointAverage> _monthlyAverages = [];
    private IReadOnlyList<ScoringVersionDetails> _versions = [];
    private readonly List<Button> _versionActionButtons = [];
    private bool _isListening;
    private bool _isActionRunning;

    public PointsPage(
        ClientDatabaseService clientDb,
        PointsService points,
        string username)
    {
        _clientDb = clientDb;
        _points = points;
        _username = username;
        BackgroundColor = Color.FromArgb("#1A1A2E");

        _chartHeading = CreateHeading();
        _thirtyDaysButton = CreateRangeButton();
        _ninetyDaysButton = CreateRangeButton();
        _twelveMonthsButton = CreateRangeButton();
        _thirtyDaysButton.Clicked += async (_, _) => await ChangeRangeAsync(ChartRange.ThirtyDays);
        _ninetyDaysButton.Clicked += async (_, _) => await ChangeRangeAsync(ChartRange.NinetyDays);
        _twelveMonthsButton.Clicked += async (_, _) => await ChangeRangeAsync(ChartRange.TwelveMonths);
        _chart = new PointsChart(240);
        _monthlyHeading = CreateHeading();
        _monthlyTable = new VerticalStackLayout { Spacing = 4 };
        _scoringHeading = CreateHeading();
        _newVersionButton = CreatePrimaryButton();
        _newVersionButton.Clicked += async (_, _) => await CreateVersionAsync();
        _versionList = new VerticalStackLayout { Spacing = 10 };

        Content = new ScrollView
        {
            Content = new VerticalStackLayout
            {
                Padding = new Thickness(20),
                Spacing = 14,
                Children =
                {
                    _chartHeading,
                    new HorizontalStackLayout
                    {
                        Spacing = 8,
                        Children =
                        {
                            _thirtyDaysButton,
                            _ninetyDaysButton,
                            _twelveMonthsButton
                        }
                    },
                    _chart,
                    _monthlyHeading,
                    new ScrollView
                    {
                        Orientation = ScrollOrientation.Horizontal,
                        Content = _monthlyTable
                    },
                    _scoringHeading,
                    _newVersionButton,
                    _versionList
                }
            }
        };
        ApplyLocalizedStrings();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (!_isListening)
        {
            _points.PointsChanged += HandlePointsChanged;
            _isListening = true;
        }
        await LoadAsync();
    }

    internal override async Task RefreshAfterSyncAsync()
    {
        await base.RefreshAfterSyncAsync();
        await LoadAsync();
    }

    protected override void OnDisappearing()
    {
        if (_isListening)
        {
            _points.PointsChanged -= HandlePointsChanged;
            _isListening = false;
        }
        base.OnDisappearing();
    }

    protected override void ApplyLocalizedStrings()
    {
        Title = AppStrings.PointsTitle;
        _chartHeading.Text = AppStrings.PointHistory;
        _thirtyDaysButton.Text = AppStrings.PointRangeThirtyDays;
        _ninetyDaysButton.Text = AppStrings.PointRangeNinetyDays;
        _twelveMonthsButton.Text = AppStrings.PointRangeTwelveMonths;
        _monthlyHeading.Text = AppStrings.MonthlyPointAverages;
        _scoringHeading.Text = AppStrings.ScoringVersions;
        _newVersionButton.Text = AppStrings.NewScoringVersion;
        UpdateRangeButtons();
        RenderMonthlyTable();
        RenderVersions();
    }

    private async Task LoadAsync()
    {
        await LoadChartAsync();
        _monthlyAverages = await _points.GetMonthlyAveragesAsync(_clientDb, _username);
        _versions = await _points.GetVersionsAsync(_clientDb, _username);
        RenderMonthlyTable();
        RenderVersions();
    }

    private async Task LoadChartAsync()
    {
        DateTime today = DateTime.Today;
        _chartData = _range switch
        {
            ChartRange.ThirtyDays => await _points.GetDailyTotalsAsync(
                _clientDb, _username, today.AddDays(-29), today),
            ChartRange.NinetyDays => await _points.GetDailyTotalsAsync(
                _clientDb, _username, today.AddDays(-89), today),
            _ => await _points.GetLastTwelveMonthlyTotalsAsync(
                _clientDb, _username, today)
        };
        _chart.SetData(
            _chartData,
            _range == ChartRange.TwelveMonths,
            today);
    }

    private async Task ChangeRangeAsync(ChartRange range)
    {
        if (_range == range || _isActionRunning) return;
        _range = range;
        UpdateRangeButtons();
        await LoadChartAsync();
    }

    private void UpdateRangeButtons()
    {
        SetSelected(_thirtyDaysButton, _range == ChartRange.ThirtyDays);
        SetSelected(_ninetyDaysButton, _range == ChartRange.NinetyDays);
        SetSelected(_twelveMonthsButton, _range == ChartRange.TwelveMonths);
    }

    private void RenderMonthlyTable()
    {
        _monthlyTable.Children.Clear();
        var table = new Grid
        {
            ColumnSpacing = 14,
            RowSpacing = 6,
            ColumnDefinitions =
            {
                new ColumnDefinition(new GridLength(100)),
                new ColumnDefinition(new GridLength(80)),
                new ColumnDefinition(new GridLength(90)),
                new ColumnDefinition(new GridLength(120)),
                new ColumnDefinition(new GridLength(130))
            }
        };
        AddTableCell(table, AppStrings.Month, 0, 0, true);
        AddTableCell(table, AppStrings.TotalPoints, 1, 0, true);
        AddTableCell(table, AppStrings.ActiveDays, 2, 0, true);
        AddTableCell(table, AppStrings.AverageActiveDay, 3, 0, true);
        AddTableCell(table, AppStrings.AverageCalendarDay, 4, 0, true);
        int row = 1;
        foreach (var month in _monthlyAverages)
        {
            AddTableCell(table, month.Month.ToString("MM/yyyy"), 0, row);
            AddTableCell(table, month.TotalPoints.ToString(), 1, row);
            AddTableCell(table, month.ActiveDays.ToString(), 2, row);
            AddTableCell(table, month.AveragePerActiveDay.ToString("0.0"), 3, row);
            AddTableCell(table, month.AveragePerCalendarDay.ToString("0.0"), 4, row);
            row++;
        }
        _monthlyTable.Children.Add(table);
        if (_monthlyAverages.Count == 0)
        {
            _monthlyTable.Children.Add(new Label
            {
                Text = AppStrings.NoPointHistory,
                TextColor = Color.FromArgb("#AAAAAA")
            });
        }
    }

    private void RenderVersions()
    {
        _versionList.Children.Clear();
        _versionActionButtons.Clear();
        var ordered = _versions
            .OrderBy(item => item.Version.CreatedAt)
            .ThenBy(item => item.Version.Id)
            .ToList();
        var versionNumbers = ordered
            .Select((item, index) => (item.Version.Id, Number: index + 1))
            .ToDictionary(item => item.Id, item => item.Number);
        foreach (var details in _versions)
        {
            int number = versionNumbers[details.Version.Id];
            string note = GetVersionNote(details.Version.Note, versionNumbers);
            var labels = new List<Label>
            {
                new()
                {
                    Text = AppStrings.ScoringVersionTitle(number, details.Version.IsActive),
                    TextColor = Colors.White,
                    FontAttributes = FontAttributes.Bold,
                    FontSize = 17
                },
                new()
                {
                    Text = AppStrings.ScoringVersionDate(details.Version.CreatedAt.ToLocalTime()),
                    TextColor = Color.FromArgb("#BDBDBD")
                }
            };
            if (!string.IsNullOrWhiteSpace(note))
            {
                labels.Add(new Label
                {
                    Text = note,
                    TextColor = Color.FromArgb("#E0E0E0")
                });
            }
            foreach (var rule in details.Rules)
            {
                labels.Add(new Label
                {
                    Text = AppStrings.ScoringRule(rule.ActionCode, rule.Points),
                    TextColor = Color.FromArgb("#90CAF9")
                });
            }

            var actions = new HorizontalStackLayout { Spacing = 6 };
            if (!details.Version.IsActive)
            {
                var revertButton = CreateSecondaryButton(AppStrings.RevertScoringVersion);
                revertButton.Clicked += async (_, _) => await RevertAsync(details.Version.Id, number);
                actions.Children.Add(revertButton);
                _versionActionButtons.Add(revertButton);
            }
            var recalculateButton = CreateSecondaryButton(AppStrings.RecalculatePointHistory);
            recalculateButton.Clicked += async (_, _) => await RecalculateAsync(details.Version.Id, number);
            actions.Children.Add(recalculateButton);
            _versionActionButtons.Add(recalculateButton);

            var content = new VerticalStackLayout { Spacing = 6 };
            foreach (var label in labels)
                content.Children.Add(label);
            content.Children.Add(actions);
            _versionList.Children.Add(new Frame
            {
                BackgroundColor = Color.FromArgb("#24243A"),
                BorderColor = details.Version.IsActive
                    ? Color.FromArgb("#42A5F5")
                    : Color.FromArgb("#424242"),
                CornerRadius = 8,
                Padding = new Thickness(12),
                HasShadow = false,
                Content = content
            });
        }
    }

    private async Task CreateVersionAsync()
    {
        if (_isActionRunning) return;
        _isActionRunning = true;
        SetActionsEnabled(false);
        try
        {
            int currentPoints = _versions.FirstOrDefault(item => item.Version.IsActive)?
                .Rules.FirstOrDefault(rule => rule.ActionCode == PointActionCodes.CallAttempt)?.Points ?? 1;
            string? pointsText = await DisplayPromptAsync(
                AppStrings.NewScoringVersion,
                AppStrings.CallAttemptPointsPrompt,
                AppStrings.Continue,
                AppStrings.Cancel,
                initialValue: currentPoints.ToString(),
                keyboard: Keyboard.Default);
            if (pointsText == null) return;
            if (!int.TryParse(pointsText, out int points))
            {
                await DisplayAlert(AppStrings.Error, AppStrings.PointsMustBeNumber, AppStrings.Ok);
                return;
            }
            string? note = await DisplayPromptAsync(
                AppStrings.NewScoringVersion,
                AppStrings.ScoringNotePrompt,
                AppStrings.Save,
                AppStrings.Cancel);
            if (note == null) return;
            await _points.CreateVersionAsync(_clientDb, _username, points, note);
            await LoadAsync();
        }
        finally
        {
            _isActionRunning = false;
            SetActionsEnabled(true);
        }
    }

    private async Task RevertAsync(int versionId, int versionNumber)
    {
        if (_isActionRunning) return;
        bool confirmed = await DisplayAlert(
            AppStrings.RevertScoringVersion,
            AppStrings.ConfirmScoringRevert(versionNumber),
            AppStrings.Revert,
            AppStrings.Cancel);
        if (!confirmed) return;
        _isActionRunning = true;
        SetActionsEnabled(false);
        try
        {
            await _points.RevertToVersionAsync(_clientDb, _username, versionId);
            await LoadAsync();
        }
        finally
        {
            _isActionRunning = false;
            SetActionsEnabled(true);
        }
    }

    private async Task RecalculateAsync(int versionId, int versionNumber)
    {
        if (_isActionRunning) return;
        var preview = await _points.GetRecalculationPreviewAsync(
            _clientDb, _username, versionId);
        bool confirmed = await DisplayAlert(
            AppStrings.RecalculatePointHistory,
            AppStrings.ConfirmPointRecalculation(
                versionNumber,
                preview.BeforeTotal,
                preview.AfterTotal),
            AppStrings.Recalculate,
            AppStrings.Cancel);
        if (!confirmed) return;
        _isActionRunning = true;
        SetActionsEnabled(false);
        try
        {
            await _points.RecalculateHistoryAsync(_clientDb, _username, versionId);
            await LoadAsync();
        }
        finally
        {
            _isActionRunning = false;
            SetActionsEnabled(true);
        }
    }

    private async void HandlePointsChanged(string username)
    {
        if (username != _username || !_isListening) return;
        await MainThread.InvokeOnMainThreadAsync(LoadAsync);
    }

    private string GetVersionNote(
        string note,
        IReadOnlyDictionary<int, int> versionNumbers)
    {
        if (PointsService.TryGetRevertedVersionId(note, out int sourceId))
            return AppStrings.ScoringRevertedFrom(versionNumbers.GetValueOrDefault(sourceId, sourceId));
        return string.IsNullOrWhiteSpace(note) ? AppStrings.DefaultScoringVersion : note;
    }

    private void SetActionsEnabled(bool enabled)
    {
        _newVersionButton.IsEnabled = enabled;
        foreach (var button in _versionActionButtons)
            button.IsEnabled = enabled;
    }

    private static void AddTableCell(
        Grid table,
        string text,
        int column,
        int row,
        bool heading = false)
    {
        table.Add(new Label
        {
            Text = text,
            TextColor = heading ? Colors.White : Color.FromArgb("#D0D0D0"),
            FontAttributes = heading ? FontAttributes.Bold : FontAttributes.None,
            FontSize = 12
        }, column, row);
    }

    private static Label CreateHeading() => new()
    {
        FontSize = 22,
        FontAttributes = FontAttributes.Bold,
        TextColor = Colors.White
    };

    private static Button CreateRangeButton() => new()
    {
        BackgroundColor = Color.FromArgb("#424242"),
        TextColor = Colors.White,
        CornerRadius = 7,
        FontSize = 12
    };

    private static Button CreatePrimaryButton() => new()
    {
        BackgroundColor = Color.FromArgb("#1565C0"),
        TextColor = Colors.White,
        CornerRadius = 8,
        HorizontalOptions = LayoutOptions.Start
    };

    private static Button CreateSecondaryButton(string text) => new()
    {
        Text = text,
        BackgroundColor = Color.FromArgb("#424242"),
        TextColor = Colors.White,
        CornerRadius = 6,
        FontSize = 11,
        Padding = new Thickness(8, 0)
    };

    private static void SetSelected(Button button, bool selected) =>
        button.BackgroundColor = selected
            ? Color.FromArgb("#1565C0")
            : Color.FromArgb("#424242");
}
