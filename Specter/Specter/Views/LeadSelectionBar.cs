using Specter.Models;
using Specter.Services;

namespace Specter.Views;

public sealed class LeadSelectionBar : ContentView
{
    private readonly Action _renderCards;
    private readonly Func<IReadOnlyList<Client>, Task<bool>> _archiveSelected;
    private readonly Func<IReadOnlyList<Client>, Task<bool>> _postponeSelected;
    private readonly Func<Task> _reloadAfterSave;
    private readonly Dictionary<int, Client> _knownClients = new();
    private readonly HashSet<int> _selectedIds = new();
    private readonly Button _selectButton;
    private readonly CheckBox _selectAllCheckBox;
    private readonly Label _selectAllLabel;
    private readonly Label _selectedCountLabel;
    private readonly Button _archiveButton;
    private readonly Button _postponeButton;
    private readonly Button _cancelButton;
    private readonly VerticalStackLayout _selectionPanel;
    private List<Client> _candidates = new();
    private bool _isUpdatingSelectAll;
    private bool _isActionRunning;

    public bool IsSelectionMode { get; private set; }

    public LeadSelectionBar(
        Action renderCards,
        Func<IReadOnlyList<Client>, Task<bool>> archiveSelected,
        Func<IReadOnlyList<Client>, Task<bool>> postponeSelected,
        Func<Task> reloadAfterSave)
    {
        _renderCards = renderCards;
        _archiveSelected = archiveSelected;
        _postponeSelected = postponeSelected;
        _reloadAfterSave = reloadAfterSave;

        _selectButton = CreateButton("#424242");
        _selectButton.HorizontalOptions = LayoutOptions.Start;
        _selectButton.Clicked += (_, _) => EnterSelectionMode();

        _selectAllCheckBox = new CheckBox();
        _selectAllCheckBox.CheckedChanged += (_, e) => SetAllCandidates(e.Value);
        _selectAllLabel = new Label
        {
            TextColor = Colors.White,
            VerticalTextAlignment = TextAlignment.Center
        };
        _selectedCountLabel = new Label
        {
            TextColor = Color.FromArgb("#90CAF9"),
            VerticalTextAlignment = TextAlignment.Center
        };
        _archiveButton = CreateButton("#424242");
        _archiveButton.Clicked += async (_, _) => await RunBulkActionAsync(_archiveSelected);
        _postponeButton = CreateButton("#1565C0");
        _postponeButton.Clicked += async (_, _) => await RunBulkActionAsync(_postponeSelected);
        _cancelButton = CreateButton("#424242");
        _cancelButton.Clicked += (_, _) => CancelSelection();

        _selectionPanel = new VerticalStackLayout
        {
            Spacing = 8,
            IsVisible = false,
            Children =
            {
                new HorizontalStackLayout
                {
                    Spacing = 8,
                    Children = { _selectAllCheckBox, _selectAllLabel, _selectedCountLabel, _cancelButton }
                },
                new HorizontalStackLayout
                {
                    Spacing = 8,
                    Children = { _archiveButton, _postponeButton }
                }
            }
        };

        Content = new VerticalStackLayout
        {
            Spacing = 8,
            Children = { _selectButton, _selectionPanel }
        };
        ApplyLocalizedStrings();
        UpdateState();
    }

    public void SetCandidates(IEnumerable<Client> clients)
    {
        _candidates = clients.ToList();
        foreach (var client in _candidates)
            _knownClients[client.Id] = client;
        UpdateState();
    }

    public CheckBox CreateSelectionCheckBox(Client client)
    {
        _knownClients[client.Id] = client;
        var checkBox = new CheckBox
        {
            IsChecked = _selectedIds.Contains(client.Id),
            VerticalOptions = LayoutOptions.Center
        };
        checkBox.CheckedChanged += (_, e) =>
        {
            if (e.Value)
                _selectedIds.Add(client.Id);
            else
                _selectedIds.Remove(client.Id);
            UpdateState();
        };
        return checkBox;
    }

    public void ApplyLocalizedStrings()
    {
        _selectButton.Text = AppStrings.Select;
        _selectAllLabel.Text = AppStrings.SelectAll;
        _archiveButton.Text = AppStrings.ArchiveSelected;
        _postponeButton.Text = AppStrings.PostponeSelected;
        _cancelButton.Text = AppStrings.Cancel;
        _selectedCountLabel.Text = AppStrings.SelectedCount(_selectedIds.Count);
    }

    private void EnterSelectionMode()
    {
        if (_isActionRunning || IsSelectionMode) return;
        _selectedIds.Clear();
        IsSelectionMode = true;
        UpdateState();
        _renderCards();
    }

    private void CancelSelection()
    {
        if (_isActionRunning || !IsSelectionMode) return;
        ExitSelectionMode();
        _renderCards();
    }

    private void ExitSelectionMode()
    {
        IsSelectionMode = false;
        _selectedIds.Clear();
        UpdateState();
    }

    private void SetAllCandidates(bool selected)
    {
        if (_isUpdatingSelectAll || !IsSelectionMode || _isActionRunning) return;
        foreach (var client in _candidates)
        {
            if (selected)
                _selectedIds.Add(client.Id);
            else
                _selectedIds.Remove(client.Id);
        }
        UpdateState();
        _renderCards();
    }

    private async Task RunBulkActionAsync(
        Func<IReadOnlyList<Client>, Task<bool>> action)
    {
        if (_isActionRunning || _selectedIds.Count == 0) return;

        var selectedClients = _selectedIds
            .Where(_knownClients.ContainsKey)
            .Select(id => _knownClients[id])
            .ToList();
        if (selectedClients.Count == 0) return;

        _isActionRunning = true;
        UpdateState();
        try
        {
            if (!await action(selectedClients)) return;
            ExitSelectionMode();
            await _reloadAfterSave();
        }
        finally
        {
            _isActionRunning = false;
            UpdateState();
        }
    }

    private void UpdateState()
    {
        _selectButton.IsVisible = !IsSelectionMode;
        _selectionPanel.IsVisible = IsSelectionMode;
        _selectedCountLabel.Text = AppStrings.SelectedCount(_selectedIds.Count);
        bool hasSelection = _selectedIds.Count > 0;
        _archiveButton.IsEnabled = hasSelection && !_isActionRunning;
        _postponeButton.IsEnabled = hasSelection && !_isActionRunning;
        _cancelButton.IsEnabled = !_isActionRunning;
        _selectButton.IsEnabled = !_isActionRunning;
        _selectAllCheckBox.IsEnabled = !_isActionRunning;

        bool allSelected = _candidates.Count > 0 &&
            _candidates.All(client => _selectedIds.Contains(client.Id));
        _isUpdatingSelectAll = true;
        _selectAllCheckBox.IsChecked = allSelected;
        _isUpdatingSelectAll = false;
    }

    private static Button CreateButton(string color) => new()
    {
        FontSize = 12,
        HeightRequest = 36,
        Padding = new Thickness(10, 0),
        BackgroundColor = Color.FromArgb(color),
        TextColor = Colors.White,
        CornerRadius = 6
    };
}
