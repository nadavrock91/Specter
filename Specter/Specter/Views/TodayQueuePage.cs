using Specter.Models;
using Specter.Services;

namespace Specter.Views;

public sealed class TodayQueuePage : LocalizedContentPage
{
    private readonly ClientDatabaseService _clientDb;
    private readonly string _username;
    private readonly VerticalStackLayout _queueList;
    private readonly LeadSelectionBar _selection;
    private readonly LeadLabelLegend _legend;
    private readonly Picker _sort = new() { TextColor = Colors.White };
    private Dictionary<int, SalesGamePriority> _priorities = new();
    private bool _sortByLlm;
    private List<Client> _clients = new();
    private bool _isActionRunning;

    public TodayQueuePage(ClientDatabaseService clientDb, string username)
    {
        _clientDb = clientDb;
        _username = username;
        _legend = new LeadLabelLegend(username, RenderQueue);
        BackgroundColor = Color.FromArgb("#1A1A2E");
        _queueList = new VerticalStackLayout { Spacing = 6 };
        _selection = new LeadSelectionBar(RenderQueue,
            clients => BulkArchivePage.RunAsync(Navigation, _clientDb, clients),
            clients => BulkPostponePage.RunAsync(Navigation, _clientDb, clients), LoadQueueAsync);
        _sort.SelectedIndexChanged += (_, _) =>
        { _sortByLlm = _sort.SelectedIndex == 1; RenderQueue(); };

        Content = new ScrollView
        {
            Content = new VerticalStackLayout
            {
                Padding = new Thickness(16),
                Children = { _sort, _legend, _selection, _queueList }
            }
        };
        ApplyLocalizedStrings();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (!await WaitForAppearingNavigationAsync()) return;
        await LoadQueueAsync();
    }

    protected override void ApplyLocalizedStrings()
    {
        Title = AppStrings.TodaysQueue;
        _sort.Items.Clear();
        _sort.Items.Add(AppStrings.SalesGameSortCurrent);
        _sort.Items.Add(AppStrings.SalesGameSortPriority);
        _sort.SelectedIndex = _sortByLlm ? 1 : 0;
        _selection.ApplyLocalizedStrings();
        RenderQueue();
    }

    protected override Task RefreshPrivacyContentAsync()
    {
        RenderQueue();
        return Task.CompletedTask;
    }

    internal override async Task RefreshAfterSyncAsync()
    {
        await base.RefreshAfterSyncAsync();
        await LoadQueueAsync();
    }

    private async Task LoadQueueAsync()
    {
        _clients = await _clientDb.GetDueClientsAsync(_username);
        _priorities = (await new SalesGameService(_clientDb, _username).GetPrioritiesAsync())
            .ToDictionary(x => x.LeadId);
        _selection.ClearSelection(false);
        RenderQueue();
    }

    private void RenderQueue()
    {
        _queueList.Children.Clear();
        _legend.SetClients(_clients);
        var visible = _clients.Where(LeadLabelFilter.Matches).ToList();
        _selection.SetCandidates(visible);
        if (visible.Count == 0)
        {
            _queueList.Children.Add(new Label
            {
                Text = _clients.Count == 0 ? AppStrings.NothingDueToday : AppStrings.NoLeadsMatchLabel,
                TextColor = Color.FromArgb("#AAAAAA")
            });
            return;
        }

        foreach (var client in _sortByLlm
            ? visible.OrderByDescending(x => _priorities.GetValueOrDefault(x.Id)?.Score ?? -1)
                .ThenBy(x => x.ScheduledDate).ToList() : visible)
        {
            var row = new TodayQueueRow(
                client,
                () => RunActionAsync(async () =>
                {
                    await _clientDb.LogCallAttemptAsync(client.Id, client.Username);
                    return true;
                }),
                () => RunActionAsync(() => PostponeFlow.RunAsync(this, _clientDb, client)),
                () => RunActionAsync(() => ArchiveFlow.RunAsync(this, _clientDb, client)),
                LoadQueueAsync, _priorities.GetValueOrDefault(client.Id));
            _selection.ConfigureCard(row.Card, client);
            _queueList.Children.Add(row);
        }
    }

    private async Task RunActionAsync(Func<Task<bool>> action)
    {
        if (_isActionRunning) return;
        _isActionRunning = true;
        try
        {
            if (await action())
                await LoadQueueAsync();
        }
        finally
        {
            _isActionRunning = false;
        }
    }
}
