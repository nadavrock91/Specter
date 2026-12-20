using Microsoft.Maui.Layouts;
using Specter.Models;
using Specter.Services;

namespace Specter.Views;

public sealed class LeadSelectionBar : ContentView
{
    private readonly Action _renderCards;
    private readonly Func<IReadOnlyList<Client>, Task<bool>> _archiveSelected;
    private readonly Func<IReadOnlyList<Client>, Task<bool>> _postponeSelected;
    private readonly Func<Task> _reloadAfterSave;
    private readonly Func<string> _archiveLabel;
    private readonly Func<string> _postponeLabel;
    private readonly Dictionary<int, Client> _knownClients = new();
    private readonly HashSet<int> _selectedIds = new();
    private readonly Label _selectedCountLabel;
    private readonly Button _selectAllButton;
    private readonly Button _archiveButton;
    private readonly Button _postponeButton;
    private readonly Button _clearButton;
    private readonly Button _markMustCallButton;
    private readonly Button _unmarkMustCallButton;
    private readonly VerticalStackLayout _selectionPanel;
    private List<Client> _candidates = new();
    private bool _isActionRunning;

    public bool IsActionRunning => _isActionRunning;

    public LeadSelectionBar(
        Action renderCards,
        Func<IReadOnlyList<Client>, Task<bool>> archiveSelected,
        Func<IReadOnlyList<Client>, Task<bool>> postponeSelected,
        Func<Task> reloadAfterSave,
        Func<string>? archiveLabel = null,
        Func<string>? postponeLabel = null)
    {
        _renderCards = renderCards;
        _archiveSelected = archiveSelected;
        _postponeSelected = postponeSelected;
        _reloadAfterSave = reloadAfterSave;
        _archiveLabel = archiveLabel ?? (() => AppStrings.ArchiveSelected);
        _postponeLabel = postponeLabel ?? (() => AppStrings.PostponeSelected);

        _selectedCountLabel = new Label
        {
            TextColor = Color.FromArgb("#90CAF9"),
            VerticalTextAlignment = TextAlignment.Center
        };
        _selectAllButton = CreateButton("#424242");
        _selectAllButton.Clicked += (_, _) => SelectAllCandidates();
        _archiveButton = CreateButton("#424242");
        _archiveButton.Clicked += async (_, _) => await RunBulkActionAsync(_archiveSelected);
        _postponeButton = CreateButton("#1565C0");
        _postponeButton.Clicked += async (_, _) => await RunBulkActionAsync(_postponeSelected);
        _clearButton = CreateButton("#424242");
        _clearButton.Clicked += (_, _) => ClearSelection();
        _markMustCallButton = CreateButton("#8A6D00");
        _markMustCallButton.Clicked += async (_, _) => await RunBulkActionAsync(clients => SetMustCallAsync(clients, true));
        _unmarkMustCallButton = CreateButton("#424242");
        _unmarkMustCallButton.Clicked += async (_, _) => await RunBulkActionAsync(clients => SetMustCallAsync(clients, false));

        _selectionPanel = new VerticalStackLayout
        {
            Spacing = 8,
            IsVisible = false,
            Children =
            {
                new HorizontalStackLayout
                {
                    Spacing = 8,
                    Children = { _selectedCountLabel, _selectAllButton, _clearButton }
                },
                new FlexLayout
                {
                    Direction = FlexDirection.Row,
                    Wrap = FlexWrap.Wrap,
                    Children = { _archiveButton, _postponeButton, _markMustCallButton, _unmarkMustCallButton }
                }
            }
        };

        Content = _selectionPanel;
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

    public bool IsSelected(Client client) => _selectedIds.Contains(client.Id);

    public void ConfigureCard(Frame card, Client client)
    {
        _knownClients[client.Id] = client;
        bool selected = IsSelected(client);
        card.BackgroundColor = selected
            ? Color.FromArgb("#34345A")
            : Color.FromArgb("#2A2A3E");
        card.BorderColor = selected
            ? Color.FromArgb("#42A5F5")
            : Color.FromArgb("#424242");

        var tapGesture = new TapGestureRecognizer();
        tapGesture.Tapped += (_, _) => ToggleSelection(client);
        card.GestureRecognizers.Add(tapGesture);
    }

    public void ClearSelection(bool renderCards = true)
    {
        if ((_isActionRunning && renderCards) || _selectedIds.Count == 0) return;
        _selectedIds.Clear();
        UpdateState();
        if (renderCards)
            _renderCards();
    }

    public void ApplyLocalizedStrings()
    {
        _selectAllButton.Text = AppStrings.SelectAll;
        _archiveButton.Text = _archiveLabel();
        _postponeButton.Text = _postponeLabel();
        _clearButton.Text = AppStrings.Clear;
        _markMustCallButton.Text = AppStrings.MarkMustCall;
        _unmarkMustCallButton.Text = AppStrings.UnmarkMustCall;
        _selectedCountLabel.Text = AppStrings.SelectedCount(_selectedIds.Count);
    }

    private void ToggleSelection(Client client)
    {
        if (_isActionRunning) return;
        if (!_selectedIds.Add(client.Id))
            _selectedIds.Remove(client.Id);
        UpdateState();
        _renderCards();
    }

    private void SelectAllCandidates()
    {
        if (_isActionRunning) return;
        foreach (var client in _candidates)
            _selectedIds.Add(client.Id);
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
            _selectedIds.Clear();
            UpdateState();
            DiagnosticLog.Write("Bulk action caller reload started " +
                DiagnosticLog.StackState(Shell.Current?.Navigation));
            await _reloadAfterSave();
            DiagnosticLog.Write("Bulk action caller reload finished " +
                DiagnosticLog.StackState(Shell.Current?.Navigation));
        }
        finally
        {
            _isActionRunning = false;
            UpdateState();
        }
    }

    private static async Task<bool> SetMustCallAsync(IReadOnlyList<Client> clients, bool enabled)
    {
        var db = MauiProgram.AppServices?.GetService(typeof(ClientDatabaseService)) as ClientDatabaseService;
        var active = clients.Where(c => !c.IsArchived && !c.IsExpired).ToList();
        if (db == null || active.Count == 0) return false;
        await db.SetMustCallAsync(active[0].Username, active.Select(c => c.Id), enabled);
        foreach (var client in active.Where(c => c.IsMustCall != enabled))
        {
            client.IsMustCall = enabled;
            client.MustCallSetAt = enabled ? DateTime.UtcNow : null;
        }
        return true;
    }

    private void UpdateState()
    {
        bool hasSelection = _selectedIds.Count > 0;
        _selectionPanel.IsVisible = hasSelection;
        _selectedCountLabel.Text = AppStrings.SelectedCount(_selectedIds.Count);
        _archiveButton.IsEnabled = hasSelection && !_isActionRunning;
        _postponeButton.IsEnabled = hasSelection && !_isActionRunning;
        _markMustCallButton.IsEnabled = hasSelection && !_isActionRunning;
        _unmarkMustCallButton.IsEnabled = hasSelection && !_isActionRunning;
        _clearButton.IsEnabled = hasSelection && !_isActionRunning;
        _selectAllButton.IsEnabled = _candidates.Count > 0 && !_isActionRunning;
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
