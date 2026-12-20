using Specter.Models;
using Specter.Services;

namespace Specter.Views;

public sealed class MustCallPage : LocalizedContentPage
{
    private readonly ClientDatabaseService _db;
    private readonly string _username;
    private readonly VerticalStackLayout _list = new() { Spacing = 8 };
    private readonly Label _expiredWarning = new() { TextColor = Color.FromArgb("#FF7043") };
    private List<Client> _clients = new();
    private int _expiredCount;

    public MustCallPage(ClientDatabaseService db, string username)
    {
        _db = db;
        _username = username;
        BackgroundColor = Color.FromArgb("#1A1A2E");
        Content = new ScrollView
        {
            Content = new VerticalStackLayout
            {
                Padding = new Thickness(16), Spacing = 10,
                Children = { _expiredWarning, _list }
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
        _expiredCount = await _db.GetExpiredMustCallCountAsync(_username);
        Render();
    }

    private void Render()
    {
        _list.Children.Clear();
        _expiredWarning.IsVisible = _expiredCount > 0;
        _expiredWarning.Text = AppStrings.ExpiredMustCallWarning(_expiredCount);
        if (_clients.Count == 0)
        {
            _list.Children.Add(new Label { Text = AppStrings.MustCallEmpty, TextColor = Colors.White });
            return;
        }
        foreach (var client in _clients)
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
            _list.Children.Add(new LeadBoardCard(client, [log, postpone, archive], LoadAsync));
        }
    }

    private static Button ActionButton(string text) => new()
    {
        Text = text, BackgroundColor = Color.FromArgb("#424242"), TextColor = Colors.White
    };
}
