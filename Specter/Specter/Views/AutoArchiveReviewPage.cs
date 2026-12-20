using Specter.Models;
using Specter.Services;

namespace Specter.Views;

public sealed class AutoArchiveReviewPage : LocalizedContentPage
{
    private readonly ClientDatabaseService _database;
    private readonly string _username;
    private readonly LeadSelectionBar _selection;
    private readonly VerticalStackLayout _cards = new() { Spacing = 8 };
    private readonly Button _archiveAll = new() { BackgroundColor = Color.FromArgb("#1565C0"), TextColor = Colors.White };
    private readonly Button _keepAll = new() { BackgroundColor = Color.FromArgb("#424242"), TextColor = Colors.White };
    private List<Client> _due = [];
    private Dictionary<int, string> _categoryNames = new();
    private bool _busy;
    private readonly SemaphoreSlim _actionLock = new(1, 1);

    public AutoArchiveReviewPage(ClientDatabaseService database, string username)
    {
        _database = database;
        _username = username;
        BackgroundColor = Color.FromArgb("#1A1A2E");
        _selection = new LeadSelectionBar(RenderCards, ArchiveSelectedAsync,
            KeepSelectedAsync, ReloadAsync,
            () => AppStrings.ArchiveSelected, () => AppStrings.KeepSelected,
            enableLabelAndMustCall: false);
        _archiveAll.Clicked += async (_, _) => await RunAllAsync(ArchiveSelectedAsync, () => AppStrings.ArchiveAll);
        _keepAll.Clicked += async (_, _) => await RunAllAsync(KeepSelectedAsync, () => AppStrings.KeepAll);
        Content = new ScrollView
        {
            Content = new VerticalStackLayout
            {
                Padding = new Thickness(16),
                Spacing = 12,
                Children =
                {
                    _selection,
                    new HorizontalStackLayout
                    {
                        Spacing = 8,
                        Children = { _archiveAll, _keepAll }
                    },
                    _cards
                }
            }
        };
        ApplyLocalizedStrings();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (!await WaitForAppearingNavigationAsync()) return;
        await ReloadAsync();
    }

    protected override void OnDisappearing()
    {
        AutoArchiveReviewFlow.SuppressNextAutomaticOpen();
        base.OnDisappearing();
    }

    internal override async Task RefreshAfterSyncAsync()
    {
        await base.RefreshAfterSyncAsync();
        await ReloadAsync();
    }

    private async Task ReloadAsync()
    {
        _due = await _database.GetAutoArchiveDueLeadsAsync(_username);
        _categoryNames = (await _database.GetCategoriesAsync(_username))
            .ToDictionary(category => category.Id, category => category.Name);
        _selection.ClearSelection(renderCards: false);
        _selection.SetCandidates(_due);
        RenderCards();
    }

    private void RenderCards()
    {
        _cards.Children.Clear();
        _archiveAll.IsVisible = _due.Count > 0;
        _keepAll.IsVisible = _due.Count > 0;
        if (_due.Count == 0)
        {
            _cards.Children.Add(new Label
            {
                Text = AppStrings.ReviewAutoArchiveEmpty,
                TextColor = Color.FromArgb("#AAAAAA")
            });
            return;
        }

        foreach (var client in _due)
        {
            var info = new VerticalStackLayout { Spacing = 4 };
            info.Children.Add(new Label
            {
                Text = AppStrings.PrivacyMode ? AppStrings.Mask(client.Name) : client.Name,
                TextColor = Colors.White,
                FontSize = 16,
                FontAttributes = FontAttributes.Bold
            });
            info.Children.Add(new Label { Text = client.Title, TextColor = Colors.White });
            info.Children.Add(AppLayout.KeepLeftToRight(new Label
            {
                Text = AppStrings.PrivacyMode ? AppStrings.Mask(client.PhoneNumber) : client.PhoneNumber,
                TextColor = Color.FromArgb("#CCCCCC")
            }));
            info.Children.Add(new Label
            {
                Text = _categoryNames.TryGetValue(client.CategoryId ?? 0, out var name)
                    ? $"{AppStrings.CategoryLabel}: {name}"
                    : $"{AppStrings.CategoryLabel}: {AppStrings.NoLeadType}",
                TextColor = Color.FromArgb("#CCCCCC")
            });
            info.Children.Add(new LeadCardAgeInfo(client));
            info.Children.Add(new MustCallBadge(client));
            if (client.ScheduledDate.HasValue)
                info.Children.Add(new Label
                {
                    Text = $"{AppStrings.ScheduledDate}: {AppLayout.FixedText(client.ScheduledDate.Value.ToString("d"))}",
                    TextColor = Color.FromArgb("#CCCCCC")
                });
            var card = new Frame
            {
                Padding = new Thickness(12),
                CornerRadius = 8,
                HasShadow = false,
                Content = info
            };
            _selection.ConfigureCard(card, client);
            _cards.Children.Add(card);
        }
    }

    private async Task<bool> ArchiveSelectedAsync(IReadOnlyList<Client> clients)
    {
        if (!await _actionLock.WaitAsync(0)) return false;
        try
        {
            await ArchiveFlow.ArchiveAutoNoContactAsync(_database, _username,
                clients.Select(client => client.Id));
            return true;
        }
        catch (Exception exception)
        {
            System.Diagnostics.Debug.WriteLine($"[AutoArchiveReview.Archive] {exception}");
            await DisplayAlert(AppStrings.Error, AppStrings.DatabaseError(exception.Message), AppStrings.Ok);
            return false;
        }
        finally { _actionLock.Release(); }
    }

    private async Task<bool> KeepSelectedAsync(IReadOnlyList<Client> clients)
    {
        if (!await _actionLock.WaitAsync(0)) return false;
        try
        {
            await _database.KeepAutoArchiveLeadsAsync(_username,
                clients.Select(client => client.Id));
            return true;
        }
        catch (Exception exception)
        {
            System.Diagnostics.Debug.WriteLine($"[AutoArchiveReview.Keep] {exception}");
            await DisplayAlert(AppStrings.Error, AppStrings.DatabaseError(exception.Message), AppStrings.Ok);
            return false;
        }
        finally { _actionLock.Release(); }
    }

    private async Task RunAllAsync(Func<IReadOnlyList<Client>, Task<bool>> action, Func<string> actionName)
    {
        if (_busy || _due.Count == 0) return;
        if (_due.Count > 1 && !await DisplayAlert(AppStrings.Confirm,
                AppStrings.BulkActionConfirm(actionName(), _due.Count),
                AppStrings.Confirm, AppStrings.Cancel)) return;
        _busy = true;
        _archiveAll.IsEnabled = false;
        _keepAll.IsEnabled = false;
        try
        {
            if (await action(_due)) await ReloadAsync();
        }
        finally
        {
            _busy = false;
            _archiveAll.IsEnabled = true;
            _keepAll.IsEnabled = true;
        }
    }

    protected override void ApplyLocalizedStrings()
    {
        Title = AppStrings.ReviewAutoArchiveTitle;
        _archiveAll.Text = AppStrings.ArchiveAll;
        _keepAll.Text = AppStrings.KeepAll;
        _selection.ApplyLocalizedStrings();
        RenderCards();
    }

    protected override Task RefreshPrivacyContentAsync()
    {
        RenderCards();
        return Task.CompletedTask;
    }
}
