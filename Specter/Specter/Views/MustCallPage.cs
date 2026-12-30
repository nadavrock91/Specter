using Specter.Models;
using Specter.Services;

namespace Specter.Views;

public sealed class MustCallPage : LocalizedContentPage
{
    private readonly ClientDatabaseService _db;
    private readonly string _username;
    private readonly VerticalStackLayout _list = new() { Spacing = 8 };
    private readonly LeadSelectionBar _selection;
    private readonly LeadLabelLegend _legend;
    private readonly Picker _sort = new() { TextColor = Colors.White };
    private Dictionary<int, SalesGamePriority> _priorities = new();
    private bool _sortByLlm;
    private readonly Label _expiredWarning = new() { TextColor = Color.FromArgb("#FF7043") };
    private List<Client> _clients = new();
    private int _expiredCount;

    public MustCallPage(ClientDatabaseService db, string username)
    {
        _db = db;
        _username = username;
        _legend = new LeadLabelLegend(username, () => _ = RefreshFilteredCountAsync());
        BackgroundColor = Color.FromArgb("#1A1A2E");
        _selection = new LeadSelectionBar(Render,
            clients => BulkArchivePage.RunAsync(Navigation, _db, clients),
            clients => BulkPostponePage.RunAsync(Navigation, _db, clients), LoadAsync);
        _sort.SelectedIndexChanged += (_, _) =>
        { _sortByLlm = _sort.SelectedIndex == 1; Render(); };
        Content = new ScrollView
        {
            Content = new VerticalStackLayout
            {
                Padding = new Thickness(16), Spacing = 10,
                Children = { _expiredWarning, _sort, _legend, _selection, _list }
            }
        };
        ApplyLocalizedStrings();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (!await WaitForAppearingNavigationAsync()) return;
        await LoadAsync();
    }

    protected override void ApplyLocalizedStrings()
    {
        Title = AppStrings.MustCallTitle;
        _sort.Items.Clear();
        _sort.Items.Add(AppStrings.SalesGameSortCurrent);
        _sort.Items.Add(AppStrings.SalesGameSortPriority);
        _sort.SelectedIndex = _sortByLlm ? 1 : 0;
        _selection.ApplyLocalizedStrings();
        Render();
    }

    protected override Task RefreshPrivacyContentAsync()
    {
        Render();
        return Task.CompletedTask;
    }

    internal override async Task RefreshAfterSyncAsync()
    {
        await base.RefreshAfterSyncAsync();
        await LoadAsync();
    }

    private async Task LoadAsync()
    {
        _clients = await _db.GetMustCallClientsAsync(_username);
        _priorities = (await new SalesGameService(_db, _username).GetPrioritiesAsync())
            .ToDictionary(x => x.LeadId);
        _expiredCount = await _db.GetExpiredMustCallCountAsync(_username, LeadLabelFilter.Selected(_username));
        _selection.ClearSelection(false);
        Render();
    }

    private async Task RefreshFilteredCountAsync()
    {
        _expiredCount = await _db.GetExpiredMustCallCountAsync(_username, LeadLabelFilter.Selected(_username));
        Render();
    }

    private void Render()
    {
        _list.Children.Clear();
        _legend.SetClients(_clients);
        var visible = _clients.Where(LeadLabelFilter.Matches).ToList();
        _selection.SetCandidates(visible);
        Title = AppStrings.MustCallCount(visible.Count);
        _expiredWarning.IsVisible = _expiredCount > 0;
        _expiredWarning.Text = AppStrings.ExpiredMustCallWarning(_expiredCount);
        if (visible.Count == 0)
        {
            _list.Children.Add(new Label { Text = _clients.Count == 0
                ? AppStrings.MustCallEmpty : AppStrings.NoLeadsMatchLabel, TextColor = Colors.White });
            return;
        }
        foreach (var client in _sortByLlm
            ? visible.OrderByDescending(x => _priorities.GetValueOrDefault(x.Id)?.Score ?? -1)
                .ThenBy(x => x.ScheduledDate).ToList() : visible)
        {
            var log = ActionButton(AppStrings.LogCall);
            log.Clicked += async (_, _) =>
            {
                await _db.LogCallAttemptAsync(client.Id, _username);
                await LoadAsync();
            };
            var postpone = ActionButton(AppStrings.Postpone);
            postpone.Clicked += async (_, _) =>
            {
                if (await PostponeFlow.RunAsync(this, _db, client)) await LoadAsync();
            };
            var archive = ActionButton(AppStrings.Archive);
            archive.Clicked += async (_, _) =>
            {
                if (await ArchiveFlow.RunAsync(this, _db, client)) await LoadAsync();
            };
            var card = new LeadBoardCard(client, [log, postpone, archive], LoadAsync,
                _priorities.GetValueOrDefault(client.Id), showMustCallAges: true,
                editAction: () => new LeadFormFlow(this, _db, _username, LoadAsync).ShowAsync(client));
            _selection.ConfigureCard(card, client);
            _list.Children.Add(card);
        }
    }

    private static Button ActionButton(string text) => new()
    {
        Text = text, BackgroundColor = Color.FromArgb("#424242"), TextColor = Colors.White
    };
}
