using Specter.Models;
using Specter.Services;

namespace Specter.Views;

public sealed class BulkPostponePage : LocalizedContentPage
{
    protected override bool ShowSharedToolbar => false;

    private readonly ClientDatabaseService _clientDb;
    private readonly List<RowState> _rows;
    private readonly Label _allLeadsLabel;
    private readonly Label _shiftAllLabel;
    private readonly Button _setAllDatesButton;
    private readonly Button[] _shiftButtons;
    private readonly Button _markAllCalledButton;
    private readonly Button _unmarkAllCalledButton;
    private readonly Button _postponeButton;
    private readonly Button _cancelButton;
    private readonly TaskCompletionSource<bool> _resultSource = new();
    private bool _isCompleting;
    private bool _isPickingDate;

    private BulkPostponePage(
        ClientDatabaseService clientDb,
        IReadOnlyList<Client> clients)
    {
        _clientDb = clientDb;
        _rows = clients.Select(CreateRow).ToList();
        BackgroundColor = Color.FromArgb("#1A1A2E");

        _setAllDatesButton = CreateActionButton("#424242");
        _setAllDatesButton.Clicked += async (_, _) => await SetAllDatesAsync();
        _allLeadsLabel = new Label { TextColor = Colors.White, FontAttributes = FontAttributes.Bold, FontSize = 17 };
        _shiftAllLabel = new Label { TextColor = Colors.White };
        _shiftButtons = new[] { -1, 1, 3, 7 }.Select(days =>
        {
            var button = CreateActionButton("#424242");
            button.FontSize = 12;
            button.Padding = new Thickness(2, 8);
            button.Clicked += (_, _) => ShiftAllDates(days);
            return button;
        }).ToArray();
        _markAllCalledButton = CreateActionButton("#424242");
        _markAllCalledButton.FontSize = 12;
        _markAllCalledButton.Clicked += (_, _) => SetAllCalled(true);
        _unmarkAllCalledButton = CreateActionButton("#424242");
        _unmarkAllCalledButton.FontSize = 12;
        _unmarkAllCalledButton.Clicked += (_, _) => SetAllCalled(false);
        _postponeButton = CreateActionButton("#1565C0");
        _postponeButton.Clicked += async (_, _) => await SaveAsync();
        _cancelButton = CreateActionButton("#424242");
        _cancelButton.Clicked += async (_, _) => await CloseAsync(false);

        var allLeadsPanel = new Frame
        {
            BackgroundColor = Color.FromArgb("#24243A"),
            BorderColor = Color.FromArgb("#424242"),
            CornerRadius = 8,
            Padding = new Thickness(12),
            HasShadow = false,
            Content = new VerticalStackLayout
            {
                Spacing = 6,
                Children =
                {
                    _allLeadsLabel,
                    _setAllDatesButton,
                    _shiftAllLabel,
                    new Grid
                    {
                        ColumnDefinitions =
                        {
                            new ColumnDefinition(GridLength.Star),
                            new ColumnDefinition(GridLength.Star),
                            new ColumnDefinition(GridLength.Star),
                            new ColumnDefinition(GridLength.Star)
                        },
                        ColumnSpacing = 4,
                        Children =
                        {
                            _shiftButtons[0],
                            _shiftButtons[1],
                            _shiftButtons[2],
                            _shiftButtons[3]
                        }
                    },
                    new Grid
                    {
                        ColumnDefinitions =
                        {
                            new ColumnDefinition(GridLength.Star),
                            new ColumnDefinition(GridLength.Star)
                        },
                        ColumnSpacing = 6,
                        Children = { _markAllCalledButton, _unmarkAllCalledButton }
                    }
                }
            }
        };
        for (int index = 0; index < _shiftButtons.Length; index++)
            Grid.SetColumn(_shiftButtons[index], index);
        Grid.SetColumn(_unmarkAllCalledButton, 1);

        var content = new VerticalStackLayout
        {
            Padding = new Thickness(16),
            Spacing = 8,
            Children = { allLeadsPanel }
        };
        foreach (var row in _rows)
            content.Children.Add(row.Card);
        content.Children.Add(new HorizontalStackLayout
        {
            Spacing = 10,
            Children = { _postponeButton, _cancelButton }
        });
        Content = new ScrollView { Content = content };

        NavigatedFrom += (_, _) =>
        {
            if (!_isCompleting && !_isPickingDate)
                _resultSource.TrySetResult(false);
        };
        ApplyLocalizedStrings();
    }

    public static async Task<bool> RunAsync(
        INavigation navigation,
        ClientDatabaseService clientDb,
        IReadOnlyList<Client> clients)
    {
        var page = new BulkPostponePage(clientDb, clients);
        DiagnosticLog.Write($"Bulk postpone opening count={clients.Count}");
        await DiagnosticNavigation.PushAsync(navigation, page);
        var result = await page._resultSource.Task;
        DiagnosticLog.Write($"Bulk postpone result returned saved={result}");
        return result;
    }

    private static RowState CreateRow(Client client)
    {
        var calledCheckBox = new CheckBox();
        var calledLabel = new Label
        {
            TextColor = Colors.White,
            VerticalTextAlignment = TextAlignment.Center
        };
        var datePicker = AppLayout.KeepLeftToRight(new DatePicker
        {
            MinimumDate = DateTime.Today,
            Date = FollowUpDatePickerPage.GetInitialDate(),
            Format = "dd/MM/yyyy",
            BackgroundColor = Color.FromArgb("#2A2A3E"),
            TextColor = Colors.White
        });
        var nameLabel = new Label
        {
            TextColor = Colors.White,
            FontAttributes = FontAttributes.Bold,
            LineBreakMode = LineBreakMode.TailTruncation,
            MaxLines = 1
        };
        var detailLabel = new Label
        {
            TextColor = Colors.White,
            LineBreakMode = LineBreakMode.TailTruncation,
            MaxLines = 1
        };
        var heading = new Grid
        {
            ColumnDefinitions =
            {
                new ColumnDefinition(new GridLength(2, GridUnitType.Star)),
                new ColumnDefinition(new GridLength(3, GridUnitType.Star))
            },
            ColumnSpacing = 8,
            Children = { nameLabel, detailLabel }
        };
        Grid.SetColumn(detailLabel, 1);
        var controls = new Grid
        {
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Auto),
                new ColumnDefinition(GridLength.Auto),
                new ColumnDefinition(GridLength.Star)
            },
            ColumnSpacing = 4,
            Children = { calledCheckBox, calledLabel, datePicker }
        };
        Grid.SetColumn(calledLabel, 1);
        Grid.SetColumn(datePicker, 2);
        var card = new Frame
        {
            BackgroundColor = Color.FromArgb("#24243A"),
            BorderColor = Color.FromArgb("#424242"),
            CornerRadius = 8,
            Padding = new Thickness(8, 4),
            HasShadow = false,
            Content = new VerticalStackLayout
            {
                Spacing = 2,
                Children = { heading, controls }
            }
        };
        MustCallVisuals.ApplyCard(card, client);
        return new RowState(client, calledCheckBox, calledLabel, datePicker, nameLabel, detailLabel, card);
    }

    private async Task SetAllDatesAsync()
    {
        if (_isCompleting || _isPickingDate) return;
        _isPickingDate = true;
        _setAllDatesButton.IsEnabled = false;
        try
        {
            DateTime? date = await FollowUpDatePickerPage.PickAsync(
                Navigation,
                () => AppStrings.SetAllDatesTo);
            if (date == null) return;
            foreach (var row in _rows)
                row.DatePicker.Date = date.Value.Date;
        }
        finally
        {
            _isPickingDate = false;
            _setAllDatesButton.IsEnabled = !_isCompleting;
        }
    }

    private void ShiftAllDates(int days)
    {
        if (_isCompleting || _isPickingDate) return;
        foreach (var row in _rows)
            row.DatePicker.Date = FollowUpDatePickerPage.ShiftDate(
                row.DatePicker.Date, days, row.DatePicker.MinimumDate);
    }

    private void SetAllCalled(bool called)
    {
        if (_isCompleting || _isPickingDate) return;
        foreach (var row in _rows)
            row.CalledCheckBox.IsChecked = called;
    }

    private async Task SaveAsync()
    {
        if (_isCompleting || _isPickingDate) return;
        _isCompleting = true;
        SetControlsEnabled(false);
        try
        {
            DiagnosticLog.Write($"Bulk postpone date save started count={_rows.Count}");
            await _clientDb.PostponeLeadsAsync(_rows.Select(row =>
                new PostponeLeadChange(
                    row.Client,
                    row.CalledCheckBox.IsChecked,
                    row.DatePicker.Date)).ToList());
            DiagnosticLog.Write($"Bulk postpone date saved count={_rows.Count}");
            await DiagnosticNavigation.PopAsync(Navigation);
            DiagnosticLog.Write("Bulk postpone popped");
            _resultSource.TrySetResult(true);
        }
        catch
        {
            _isCompleting = false;
            SetControlsEnabled(true);
            throw;
        }
    }

    private async Task CloseAsync(bool result)
    {
        if (_isCompleting || _isPickingDate) return;
        _isCompleting = true;
        SetControlsEnabled(false);
        try
        {
            await DiagnosticNavigation.PopAsync(Navigation);
            _resultSource.TrySetResult(result);
        }
        catch
        {
            _isCompleting = false;
            SetControlsEnabled(true);
            throw;
        }
    }

    private void SetControlsEnabled(bool enabled)
    {
        _setAllDatesButton.IsEnabled = enabled;
        foreach (var button in _shiftButtons) button.IsEnabled = enabled;
        _markAllCalledButton.IsEnabled = enabled;
        _unmarkAllCalledButton.IsEnabled = enabled;
        _postponeButton.IsEnabled = enabled;
        _cancelButton.IsEnabled = enabled;
        foreach (var row in _rows)
        {
            row.CalledCheckBox.IsEnabled = enabled;
            row.DatePicker.IsEnabled = enabled;
        }
    }

    private static Button CreateActionButton(string color) => new()
    {
        BackgroundColor = Color.FromArgb(color),
        TextColor = Colors.White,
        CornerRadius = 8,
        HorizontalOptions = LayoutOptions.Fill
    };

    protected override void ApplyLocalizedStrings()
    {
        Title = AppStrings.BulkPostponeTitle;
        _allLeadsLabel.Text = AppStrings.AllLeads;
        _setAllDatesButton.Text = AppStrings.SetAllDatesTo;
        _shiftAllLabel.Text = AppStrings.ShiftAllBy;
        _shiftButtons[0].Text = AppStrings.SubtractOneDay;
        _shiftButtons[1].Text = AppStrings.AddOneDay;
        _shiftButtons[2].Text = AppStrings.AddThreeDays;
        _shiftButtons[3].Text = AppStrings.AddSevenDays;
        _markAllCalledButton.Text = AppStrings.MarkAllCalled;
        _unmarkAllCalledButton.Text = AppStrings.UnmarkAllCalled;
        _postponeButton.Text = AppStrings.Postpone;
        _cancelButton.Text = AppStrings.Cancel;
        foreach (var row in _rows)
        {
            row.CalledLabel.Text = AppStrings.Called;
            row.NameLabel.Text = AppStrings.PrivacyMode
                ? AppStrings.Mask(row.Client.Name)
                : row.Client.Name;
            row.DetailLabel.Text = AppStrings.BulkPostponeLeadDetail(row.Client.Title, row.Client.Notes);
        }
    }

    private sealed class RowState(
        Client client,
        CheckBox calledCheckBox,
        Label calledLabel,
        DatePicker datePicker,
        Label nameLabel,
        Label detailLabel,
        Frame card)
    {
        public Client Client { get; } = client;
        public CheckBox CalledCheckBox { get; } = calledCheckBox;
        public Label CalledLabel { get; } = calledLabel;
        public DatePicker DatePicker { get; } = datePicker;
        public Label NameLabel { get; } = nameLabel;
        public Label DetailLabel { get; } = detailLabel;
        public Frame Card { get; } = card;
    }
}
