using Specter.Models;
using Specter.Services;

namespace Specter.Views;

public sealed class TodayQueuePage : LocalizedContentPage
{
    private readonly ClientDatabaseService _clientDb;
    private readonly string _username;
    private readonly VerticalStackLayout _queueList;
    private readonly LeadSelectionBar _selection;
    private List<Client> _clients = new();
    private bool _isActionRunning;

    public TodayQueuePage(ClientDatabaseService clientDb, string username)
    {
        _clientDb = clientDb;
        _username = username;
        BackgroundColor = Color.FromArgb("#1A1A2E");
        _queueList = new VerticalStackLayout { Spacing = 6 };
        _selection = new LeadSelectionBar(RenderQueue,
            clients => BulkArchivePage.RunAsync(Navigation, _clientDb, clients),
            clients => BulkPostponePage.RunAsync(Navigation, _clientDb, clients), LoadQueueAsync);

        Content = new ScrollView
        {
            Content = new VerticalStackLayout
            {
                Padding = new Thickness(16),
                Children = { _selection, _queueList }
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
        _selection.ClearSelection(false);
        RenderQueue();
    }

    private void RenderQueue()
    {
        _queueList.Children.Clear();
        _selection.SetCandidates(_clients);
        if (_clients.Count == 0)
        {
            _queueList.Children.Add(new Label
            {
                Text = AppStrings.NothingDueToday,
                TextColor = Color.FromArgb("#AAAAAA")
            });
            return;
        }

        foreach (var client in _clients)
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
                LoadQueueAsync);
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
