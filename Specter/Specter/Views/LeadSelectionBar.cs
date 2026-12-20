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
    private readonly Button _setLabelButton;
    private readonly Button _clearLabelButton;
    private readonly bool _enableLabelAndMustCall;
    private readonly Func<IEnumerable<Client>>? _selectAllProvider;
    private readonly Func<string> _selectAllLabel;
    private readonly VerticalStackLayout _selectionPanel;
    private List<Client> _candidates = new();
    private bool _isActionRunning;

    public bool IsActionRunning => _isActionRunning;
    public bool HasSelection => _selectedIds.Count > 0;

    public LeadSelectionBar(
        Action renderCards,
        Func<IReadOnlyList<Client>, Task<bool>> archiveSelected,
        Func<IReadOnlyList<Client>, Task<bool>> postponeSelected,
        Func<Task> reloadAfterSave,
        Func<string>? archiveLabel = null,
        Func<string>? postponeLabel = null,
        bool enableLabelAndMustCall = true,
        Func<IEnumerable<Client>>? selectAllProvider = null,
        Func<string>? selectAllLabel = null)
    {
        _renderCards = renderCards;
        _archiveSelected = archiveSelected;
        _postponeSelected = postponeSelected;
        _reloadAfterSave = reloadAfterSave;
        _archiveLabel = archiveLabel ?? (() => AppStrings.ArchiveSelected);
        _postponeLabel = postponeLabel ?? (() => AppStrings.PostponeSelected);
        _enableLabelAndMustCall = enableLabelAndMustCall;
        _selectAllProvider = selectAllProvider;
        _selectAllLabel = selectAllLabel ?? (() => AppStrings.SelectAll);

        _selectedCountLabel = new Label
        {
            TextColor = Color.FromArgb("#90CAF9"),
            VerticalTextAlignment = TextAlignment.Center
        };
        _selectAllButton = CreateButton("#424242");
        _selectAllButton.Clicked += (_, _) => SelectAllCandidates();
        _archiveButton = CreateButton("#424242");
        _archiveButton.Clicked += async (_, _) => await RunBulkActionAsync(_archiveSelected, _archiveLabel());
        _postponeButton = CreateButton("#1565C0");
        _postponeButton.Clicked += async (_, _) => await RunBulkActionAsync(_postponeSelected, _postponeLabel());
        _clearButton = CreateButton("#424242");
        _clearButton.Clicked += (_, _) => ClearSelection();
        _markMustCallButton = CreateButton("#8A6D00");
        _markMustCallButton.Clicked += async (_, _) => await RunBulkActionAsync(clients => SetMustCallAsync(clients, true), AppStrings.MarkMustCall);
        _unmarkMustCallButton = CreateButton("#424242");
        _unmarkMustCallButton.Clicked += async (_, _) => await RunBulkActionAsync(clients => SetMustCallAsync(clients, false), AppStrings.UnmarkMustCall);
        _setLabelButton = CreateButton("#424242");
        _setLabelButton.Clicked += async (_, _) => await PickLabelAsync();
        _clearLabelButton = CreateButton("#424242");
        _clearLabelButton.Clicked += async (_, _) => await RunBulkActionAsync(
            clients => SetLabelAsync(clients, null), AppStrings.ClearLabel);

        _selectionPanel = new VerticalStackLayout
        {
            Spacing = 8,
            IsVisible = true,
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
                    Children = { _archiveButton, _postponeButton, _markMustCallButton, _unmarkMustCallButton,
                        _setLabelButton, _clearLabelButton }
                }
            }
        };

        Content = _selectionPanel;
        _markMustCallButton.IsVisible = _enableLabelAndMustCall;
        _unmarkMustCallButton.IsVisible = _enableLabelAndMustCall;
        _setLabelButton.IsVisible = _enableLabelAndMustCall;
        _clearLabelButton.IsVisible = _enableLabelAndMustCall;
        ApplyLocalizedStrings();
        UpdateState();
    }

    public void SetCandidates(IEnumerable<Client> clients)
    {
        _candidates = clients.ToList();
        _selectedIds.IntersectWith(_candidates.Select(client => client.Id));
        foreach (var client in _candidates)
            _knownClients[client.Id] = client;
        UpdateState();
    }

    public bool IsSelected(Client client) => _selectedIds.Contains(client.Id);
    public void ToggleCandidate(Client client) => ToggleSelection(client);
    public void SelectClients(IEnumerable<Client> clients)
    {
        foreach (var client in clients) _selectedIds.Add(client.Id);
        UpdateState();
        _renderCards();
    }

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
        MustCallVisuals.ApplyCard(card, client, selected);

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
        _selectAllButton.Text = _selectAllLabel();
        _archiveButton.Text = _archiveLabel();
        _postponeButton.Text = _postponeLabel();
        _clearButton.Text = AppStrings.Clear;
        _markMustCallButton.Text = AppStrings.MarkMustCall;
        _unmarkMustCallButton.Text = AppStrings.UnmarkMustCall;
        _setLabelButton.Text = AppStrings.SetLabel;
        _clearLabelButton.Text = AppStrings.ClearLabel;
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
        foreach (var client in _selectAllProvider?.Invoke() ?? _candidates)
            _selectedIds.Add(client.Id);
        UpdateState();
        _renderCards();
    }

    private async Task RunBulkActionAsync(
        Func<IReadOnlyList<Client>, Task<bool>> action, string actionName)
    {
        if (_isActionRunning || _selectedIds.Count == 0) return;

        var selectedClients = _selectedIds
            .Where(_knownClients.ContainsKey)
            .Select(id => _knownClients[id])
            .ToList();
        if (selectedClients.Count == 0) return;
        if (selectedClients.Count > 1)
        {
            var page = Shell.Current?.CurrentPage;
            if (page == null || !await page.DisplayAlert(AppStrings.Confirm,
                AppStrings.BulkActionConfirm(actionName, selectedClients.Count),
                AppStrings.Confirm, AppStrings.Cancel)) return;
        }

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

    private async Task PickLabelAsync()
    {
        if (_selectedIds.Count == 0) return;
        var db = MauiProgram.AppServices?.GetService(typeof(ClientDatabaseService)) as ClientDatabaseService;
        var page = Shell.Current?.CurrentPage;
        if (db == null || page == null) return;
        var selected = _selectedIds.Where(_knownClients.ContainsKey).Select(id => _knownClients[id]).ToList();
        if (selected.Count == 0) return;
        var labels = await new LeadLabelService(db).GetAsync(selected[0].Username);
        string[] choices = labels.Select(label => $"{label.Id} · {label.Name}").ToArray();
        string? choice = await page.DisplayActionSheet(AppStrings.SetLabel, AppStrings.Cancel, null, choices);
        int index = Array.IndexOf(choices, choice);
        if (index < 0) return;
        await RunBulkActionAsync(clients => SetLabelAsync(clients, labels[index].Id),
            AppStrings.SetNamedLabel(labels[index].Name));
    }

    private static async Task<bool> SetLabelAsync(IReadOnlyList<Client> clients, int? labelId)
    {
        if (clients.Count == 0) return false;
        var db = MauiProgram.AppServices?.GetService(typeof(ClientDatabaseService)) as ClientDatabaseService;
        if (db == null) return false;
        await new LeadLabelService(db).SetForLeadsAsync(clients[0].Username, clients.Select(c => c.Id), labelId);
        foreach (var client in clients) client.LabelId = labelId;
        return true;
    }

    private static async Task<bool> SetMustCallAsync(IReadOnlyList<Client> clients, bool enabled)
    {
        var db = MauiProgram.AppServices?.GetService(typeof(ClientDatabaseService)) as ClientDatabaseService;
        var active = clients.Where(c => !c.IsArchived).ToList();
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
        _selectionPanel.IsVisible = true;
        _selectedCountLabel.Text = AppStrings.SelectedCount(_selectedIds.Count);
        _archiveButton.IsEnabled = hasSelection && !_isActionRunning;
        _postponeButton.IsEnabled = hasSelection && !_isActionRunning;
        _markMustCallButton.IsEnabled = hasSelection && !_isActionRunning;
        _unmarkMustCallButton.IsEnabled = hasSelection && !_isActionRunning;
        _setLabelButton.IsEnabled = hasSelection && !_isActionRunning;
        _clearLabelButton.IsEnabled = hasSelection && !_isActionRunning;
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
