using Specter.Models;
using Specter.Services;

namespace Specter.Views;

public sealed class BulkArchivePage : LocalizedContentPage
{
    private static readonly string[] OutcomeValues =
    [
        ArchiveOutcomeValues.Sold,
        ArchiveOutcomeValues.NotSold,
        ArchiveOutcomeValues.NotALead,
        ArchiveOutcomeValues.SoldByAnother
    ];

    protected override bool ShowSharedToolbar => false;

    private readonly ClientDatabaseService _clientDb;
    private readonly List<RowState> _rows;
    private readonly Picker _setAllPicker;
    private readonly Label _setAllLabel;
    private readonly Button _archiveButton;
    private readonly Button _cancelButton;
    private readonly TaskCompletionSource<bool> _resultSource = new();
    private bool _isUpdatingPickers;
    private bool _isCompleting;

    private BulkArchivePage(
        ClientDatabaseService clientDb,
        IReadOnlyList<Client> clients)
    {
        _clientDb = clientDb;
        _rows = clients.Select(CreateRow).ToList();
        BackgroundColor = Color.FromArgb("#1A1A2E");

        _setAllLabel = CreateLabel();
        _setAllPicker = CreateOutcomePicker();
        _setAllPicker.SelectedIndexChanged += (_, _) => ApplyOutcomeToAll();

        _archiveButton = CreateActionButton("#1565C0");
        _archiveButton.Clicked += async (_, _) => await SaveAsync();
        _cancelButton = CreateActionButton("#424242");
        _cancelButton.Clicked += async (_, _) => await CloseAsync(false);

        var content = new VerticalStackLayout
        {
            Padding = new Thickness(16),
            Spacing = 12,
            Children =
            {
                _setAllLabel,
                _setAllPicker
            }
        };
        foreach (var row in _rows)
            content.Children.Add(row.Card);
        content.Children.Add(new HorizontalStackLayout
        {
            Spacing = 10,
            Children = { _archiveButton, _cancelButton }
        });
        Content = new ScrollView { Content = content };

        NavigatedFrom += (_, _) =>
        {
            if (!_isCompleting)
                _resultSource.TrySetResult(false);
        };
        ApplyLocalizedStrings();
        UpdateArchiveEnabled();
    }

    public static async Task<bool> RunAsync(
        INavigation navigation,
        ClientDatabaseService clientDb,
        IReadOnlyList<Client> clients)
    {
        var page = new BulkArchivePage(clientDb, clients);
        await DiagnosticNavigation.PushAsync(navigation, page);
        return await page._resultSource.Task;
    }

    private RowState CreateRow(Client client)
    {
        var calledCheckBox = new CheckBox();
        var calledLabel = CreateLabel();
        var outcomeLabel = CreateLabel();
        var outcomePicker = CreateOutcomePicker();
        var conductsLabel = CreateLabel();
        var conductsEntry = new Button
        {
            BackgroundColor = Color.FromArgb("#2A2A3E"),
            TextColor = Colors.White,
            IsVisible = false
        };
        conductsLabel.IsVisible = false;

        var row = new RowState(
            client,
            calledCheckBox,
            calledLabel,
            outcomeLabel,
            outcomePicker,
            conductsLabel,
            conductsEntry,
            new Frame());
        conductsEntry.Clicked += async (_, _) =>
        {
            var prompt = new ConductsPromptPage(_clientDb, client.Username,
                row.TypeIds, row.ConductIds);
            await DiagnosticNavigation.PushAsync(Navigation, prompt);
            var result = await prompt.WaitForResultAsync();
            if (result == null) return;
            row.TypeIds = result.TypeIds;
            row.ConductIds = result.ConductIds;
            conductsEntry.Text = AppStrings.SaleSelections(row.TypeIds.Count, row.ConductIds.Count);
        };
        outcomePicker.SelectedIndexChanged += (_, _) =>
        {
            if (_isUpdatingPickers) return;
            row.Outcome = GetSelectedOutcome(outcomePicker);
            bool isSold = row.Outcome == ArchiveOutcomeValues.Sold;
            conductsLabel.IsVisible = isSold;
            conductsEntry.IsVisible = isSold;
            UpdateArchiveEnabled();
        };

        row.Card.BackgroundColor = Color.FromArgb("#24243A");
        row.Card.BorderColor = Color.FromArgb("#424242");
        row.Card.CornerRadius = 8;
        row.Card.Padding = new Thickness(12);
        row.Card.HasShadow = false;
        row.Card.Content = new VerticalStackLayout
        {
            Spacing = 8,
            Children =
            {
                new Label
                {
                    Text = client.Title,
                    TextColor = Colors.White,
                    FontSize = 16,
                    FontAttributes = FontAttributes.Bold
                },
                new Label
                {
                    Text = AppStrings.PrivacyMode ? AppStrings.Mask(client.Name) : client.Name,
                    TextColor = Colors.White
                },
                new HorizontalStackLayout
                {
                    Spacing = 6,
                    Children = { calledCheckBox, calledLabel }
                },
                outcomeLabel,
                outcomePicker,
                conductsLabel,
                conductsEntry
            }
        };
        MustCallVisuals.ApplyCard(row.Card, client);
        return row;
    }

    private void ApplyOutcomeToAll()
    {
        if (_isUpdatingPickers) return;
        string? outcome = GetSelectedOutcome(_setAllPicker);
        if (outcome == null) return;

        _isUpdatingPickers = true;
        foreach (var row in _rows)
        {
            row.Outcome = outcome;
            row.OutcomePicker.SelectedIndex = Array.IndexOf(OutcomeValues, outcome);
            bool isSold = outcome == ArchiveOutcomeValues.Sold;
            row.ConductsLabel.IsVisible = isSold;
            row.ConductsEntry.IsVisible = isSold;
        }
        _isUpdatingPickers = false;
        UpdateArchiveEnabled();
    }

    private async Task SaveAsync()
    {
        if (_isCompleting || _rows.Any(row => row.Outcome == null)) return;
        if (_rows.Any(row => row.Outcome == ArchiveOutcomeValues.Sold && row.TypeIds.Count == 0))
        {
            await DisplayAlert(AppStrings.SalesTitle, AppStrings.ChooseSaleType, AppStrings.Ok);
            return;
        }
        _isCompleting = true;
        SetButtonsEnabled(false);
        try
        {
            var names = (await new SalesService(_clientDb).GetConductsAsync(_rows[0].Client.Username))
                .ToDictionary(x => x.Id, x => x.Name);
            await _clientDb.ArchiveLeadsAsync(_rows.Select(row =>
                new ArchiveLeadChange(
                    row.Client,
                    row.CalledCheckBox.IsChecked,
                    row.Outcome!,
                    string.Join(", ", row.ConductIds.Where(names.ContainsKey).Select(id => names[id])),
                    row.TypeIds, row.ConductIds)).ToList());
            await DiagnosticNavigation.PopAsync(Navigation);
            _resultSource.TrySetResult(true);
        }
        catch
        {
            _isCompleting = false;
            SetButtonsEnabled(true);
            throw;
        }
    }

    private async Task CloseAsync(bool result)
    {
        if (_isCompleting) return;
        _isCompleting = true;
        SetButtonsEnabled(false);
        try
        {
            await DiagnosticNavigation.PopAsync(Navigation);
            _resultSource.TrySetResult(result);
        }
        catch
        {
            _isCompleting = false;
            SetButtonsEnabled(true);
            throw;
        }
    }

    private void SetButtonsEnabled(bool enabled)
    {
        _cancelButton.IsEnabled = enabled;
        _setAllPicker.IsEnabled = enabled;
        foreach (var row in _rows)
        {
            row.CalledCheckBox.IsEnabled = enabled;
            row.OutcomePicker.IsEnabled = enabled;
            row.ConductsEntry.IsEnabled = enabled;
        }
        UpdateArchiveEnabled();
    }

    private void UpdateArchiveEnabled() =>
        _archiveButton.IsEnabled = !_isCompleting &&
            _rows.All(row => row.Outcome != null);

    private static string? GetSelectedOutcome(Picker picker) =>
        picker.SelectedIndex >= 0 && picker.SelectedIndex < OutcomeValues.Length
            ? OutcomeValues[picker.SelectedIndex]
            : null;

    private static Picker CreateOutcomePicker() => new()
    {
        BackgroundColor = Color.FromArgb("#2A2A3E"),
        TextColor = Colors.White,
        TitleColor = Color.FromArgb("#AAAAAA")
    };

    private static Label CreateLabel() => new()
    {
        TextColor = Colors.White,
        VerticalTextAlignment = TextAlignment.Center
    };

    private static Button CreateActionButton(string color) => new()
    {
        BackgroundColor = Color.FromArgb(color),
        TextColor = Colors.White,
        CornerRadius = 8,
        HorizontalOptions = LayoutOptions.Fill
    };

    protected override void ApplyLocalizedStrings()
    {
        Title = AppStrings.BulkArchiveTitle;
        _setAllLabel.Text = AppStrings.SetAllOutcomesTo;
        _archiveButton.Text = AppStrings.Archive;
        _cancelButton.Text = AppStrings.Cancel;

        _isUpdatingPickers = true;
        PopulatePicker(_setAllPicker, GetSelectedOutcome(_setAllPicker));
        foreach (var row in _rows)
        {
            row.CalledLabel.Text = AppStrings.Called;
            row.OutcomeLabel.Text = AppStrings.Outcome;
            row.ConductsLabel.Text = AppStrings.SaleConductsPrompt;
            row.ConductsEntry.Text = AppStrings.SaleSelections(row.TypeIds.Count, row.ConductIds.Count);
            PopulatePicker(row.OutcomePicker, row.Outcome);
            if (row.Card.Content is VerticalStackLayout layout && layout.Children[1] is Label nameLabel)
                nameLabel.Text = AppStrings.PrivacyMode
                    ? AppStrings.Mask(row.Client.Name)
                    : row.Client.Name;
        }
        _isUpdatingPickers = false;
    }

    private static void PopulatePicker(Picker picker, string? selectedOutcome)
    {
        picker.Items.Clear();
        picker.Title = AppStrings.ChooseOutcome;
        picker.Items.Add(AppStrings.ArchiveOutcomeSold);
        picker.Items.Add(AppStrings.ArchiveOutcomeNotSold);
        picker.Items.Add(AppStrings.ArchiveOutcomeNotALead);
        picker.Items.Add(AppStrings.ArchiveOutcomeSoldByAnother);
        picker.SelectedIndex = selectedOutcome == null
            ? -1
            : Array.IndexOf(OutcomeValues, selectedOutcome);
    }

    private sealed class RowState(
        Client client,
        CheckBox calledCheckBox,
        Label calledLabel,
        Label outcomeLabel,
        Picker outcomePicker,
        Label conductsLabel,
        Button conductsEntry,
        Frame card)
    {
        public Client Client { get; } = client;
        public CheckBox CalledCheckBox { get; } = calledCheckBox;
        public Label CalledLabel { get; } = calledLabel;
        public Label OutcomeLabel { get; } = outcomeLabel;
        public Picker OutcomePicker { get; } = outcomePicker;
        public Label ConductsLabel { get; } = conductsLabel;
        public Button ConductsEntry { get; } = conductsEntry;
        public IReadOnlyList<int> TypeIds { get; set; } = [];
        public IReadOnlyList<int> ConductIds { get; set; } = [];
        public Frame Card { get; } = card;
        public string? Outcome { get; set; }
    }
}
