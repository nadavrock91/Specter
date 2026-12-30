using System.Globalization;
using Specter.Models;
using Specter.Services;

namespace Specter.Views;

public class ExpiredClientsPage : LocalizedContentPage
{
    private readonly ClientDatabaseService _clientDb;
    private readonly string _username;
    private readonly Entry _searchEntry;
    private readonly VerticalStackLayout _listLayout;
    private readonly ScrollView _listScroll;
    private readonly LeadBoard _board;
    private readonly LeadBoardViewControls _viewControls;
    private readonly LeadSelectionBar _selectionBar;
    private List<Client> _clients = new();
    private List<ClientCategory> _categories = new();
    private bool _isActionRunning;

    public ExpiredClientsPage(ClientDatabaseService clientDb, string username)
    {
        _clientDb = clientDb;
        _username = username;

        Title = AppStrings.ExpiredClients;
        BackgroundColor = Color.FromArgb("#1A1A2E");

        _searchEntry = new Entry
        {
            Placeholder = AppStrings.SearchPlaceholder,
            BackgroundColor = Color.FromArgb("#2A2A3E"),
            TextColor = Colors.White,
            PlaceholderColor = Color.FromArgb("#888")
        };
        _searchEntry.TextChanged += (_, _) => ApplySearchFilter();

        _listLayout = new VerticalStackLayout { Spacing = 10 };
        _selectionBar = new LeadSelectionBar(
            ApplySearchFilter,
            selected => BulkArchivePage.RunAsync(Navigation, _clientDb, selected),
            selected => BulkPostponePage.RunAsync(Navigation, _clientDb, selected),
            LoadClientsAsync);
        _viewControls = new LeadBoardViewControls("expired");
        _viewControls.Changed += ApplySearchFilter;
        _listScroll = new ScrollView { Content = _listLayout };
        _board = new LeadBoard { IsVisible = false };
        var contentViews = new Grid();
        contentViews.Add(_listScroll);
        contentViews.Add(_board);

        var contentGrid = new Grid
        {
            Padding = new Thickness(16),
            RowSpacing = 12,
            RowDefinitions =
            {
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Star)
            }
        };
        contentGrid.Add(_selectionBar, 0, 0);
        contentGrid.Add(_searchEntry, 0, 1);
        contentGrid.Add(_viewControls, 0, 2);
        contentGrid.Add(contentViews, 0, 3);
        Content = contentGrid;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (!await WaitForAppearingNavigationAsync()) return;
        await LoadClientsAsync();
    }

    internal override async Task RefreshAfterSyncAsync()
    {
        await base.RefreshAfterSyncAsync();
        await LoadClientsAsync();
    }

    private async Task LoadClientsAsync()
    {
        _selectionBar.ClearSelection(renderCards: false);
        _clients = await _clientDb.GetExpiredClientsAsync(_username);
        _categories = await _clientDb.GetCategoriesAsync(_username);
        ApplySearchFilter();
    }

    private void ApplySearchFilter()
    {
        string query = _searchEntry.Text?.Trim() ?? "";
        var filtered = query.Length == 0
            ? _clients
            : _clients.Where(client =>
                client.Name.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                client.Title.Contains(query, StringComparison.OrdinalIgnoreCase))
                .ToList();
        RenderList(filtered);
    }

    private void RenderList(List<Client> clients)
    {
        _selectionBar.SetCandidates(clients);
        bool boardView = _viewControls.ViewMode == LeadListViewMode.Board;
        _listScroll.IsVisible = !boardView;
        _board.IsVisible = boardView;
        if (boardView)
        {
            _board.Render(
                clients,
                _categories,
                _viewControls.GroupingMode,
                BuildBoardCard);
            return;
        }

        _listLayout.Children.Clear();

        foreach (var client in clients)
        {
            string scheduledDate = client.ScheduledDate?.ToString(
                "dd/MM/yyyy", CultureInfo.InvariantCulture) ?? "";
            string expiredDate = client.ExpiredAt?.ToLocalTime().ToString(
                "dd/MM/yyyy", CultureInfo.InvariantCulture) ?? "";
            int daysOverdue = client.ScheduledDate.HasValue
                ? Math.Max(0, (DateTime.Today - client.ScheduledDate.Value.Date).Days)
                : 0;

            var postponeButton = new Button
            {
                Text = AppStrings.Postpone,
                FontSize = 11,
                HeightRequest = 30,
                BackgroundColor = Color.FromArgb("#1565C0"),
                TextColor = Colors.White,
                CornerRadius = 6
            };
            postponeButton.Clicked += async (_, _) =>
            {
                if (_isActionRunning) return;
                _isActionRunning = true;
                try
                {
                    if (!await PostponeFlow.RunAsync(this, _clientDb, client)) return;
                    await LoadClientsAsync();
                }
                finally
                {
                    _isActionRunning = false;
                }
            };

            var archiveButton = new Button
            {
                Text = AppStrings.Archive,
                FontSize = 11,
                HeightRequest = 30,
                BackgroundColor = Color.FromArgb("#424242"),
                TextColor = Color.FromArgb("#AAAAAA"),
                CornerRadius = 6
            };
            archiveButton.Clicked += async (_, _) =>
            {
                if (_isActionRunning) return;
                _isActionRunning = true;
                try
                {
                    if (!await ArchiveFlow.RunAsync(this, _clientDb, client)) return;
                    await LoadClientsAsync();
                }
                finally
                {
                    _isActionRunning = false;
                }
            };

            var lookoutButton = new Button
            {
                Text = AppStrings.LookoutAction,
                FontSize = 11,
                HeightRequest = 30,
                BackgroundColor = Color.FromArgb("#424242"),
                TextColor = Color.FromArgb("#90CAF9"),
                CornerRadius = 6
            };
            lookoutButton.Clicked += async (_, _) =>
            {
                if (_isActionRunning) return;
                _isActionRunning = true;
                try
                {
                    if (!await LookoutFlow.RunAsync(this, _clientDb, client)) return;
                    await LoadClientsAsync();
                }
                finally
                {
                    _isActionRunning = false;
                }
            };

            var cardContent = new VerticalStackLayout
            {
                Spacing = 5,
                Children =
                {
                    new MustCallBadge(client),
                    new LeadLabelControl(client, LoadClientsAsync),
                    new Label
                    {
                        Text = AppStrings.ExpiredOn(expiredDate),
                        TextColor = Color.FromArgb("#888"),
                        FontSize = 12
                    },
                    new Label
                    {
                        Text = client.Title,
                        TextColor = Colors.White,
                        FontSize = 16,
                        FontAttributes = FontAttributes.Bold
                    },
                    new Label
                    {
                        Text = AppStrings.PrivacyMode
                            ? AppStrings.Mask(client.Name)
                            : client.Name,
                        TextColor = Colors.White
                    },
                    AppLayout.KeepLeftToRight(new Label
                    {
                        Text = AppStrings.PrivacyMode
                            ? AppStrings.Mask(client.PhoneNumber)
                            : client.PhoneNumber,
                        TextColor = Color.FromArgb("#90CAF9")
                    }),
                    AppLayout.KeepLeftToRight(new Label
                    {
                        Text = client.ClientNumber,
                        TextColor = Color.FromArgb("#CCCCCC")
                    }),
                    new Label
                    {
                        Text = client.Notes,
                        TextColor = Color.FromArgb("#CCCCCC")
                    },
                    new Label
                    {
                        Text = AppStrings.OriginalScheduledDate(scheduledDate),
                        TextColor = Color.FromArgb("#FFD54F"),
                        FontSize = 13
                    },
                    new Label
                    {
                        Text = AppStrings.DaysOverdue(daysOverdue),
                        TextColor = Color.FromArgb("#FF7043"),
                        FontSize = 13,
                        FontAttributes = FontAttributes.Bold
                    },
                    new AutoArchiveNote(client),
                    new HorizontalStackLayout
                    {
                        Spacing = 8,
                        HorizontalOptions = LayoutOptions.End,
                        Children = { postponeButton, lookoutButton, archiveButton }
                    }
                }
            };

            var card = new Frame
            {
                BackgroundColor = Color.FromArgb("#2A2A3E"),
                BorderColor = Color.FromArgb("#424242"),
                CornerRadius = 8,
                Padding = new Thickness(12),
                HasShadow = false,
                Content = cardContent
            };
            _selectionBar.ConfigureCard(card, client);
            _listLayout.Children.Add(card);
        }
    }

    private View BuildBoardCard(Client client)
    {
        var card = new LeadBoardCard(client,
        [
            CreateBoardActionButton(
                AppStrings.Postpone,
                "#FFFFFF",
                async () =>
                {
                    if (await PostponeFlow.RunAsync(this, _clientDb, client))
                        await LoadClientsAsync();
                },
                "#1565C0"),
            CreateBoardActionButton(
                AppStrings.LookoutAction,
                "#90CAF9",
                async () =>
                {
                    if (await LookoutFlow.RunAsync(this, _clientDb, client))
                        await LoadClientsAsync();
                }),
            CreateBoardActionButton(
                AppStrings.Archive,
                "#AAAAAA",
                async () =>
                {
                    if (await ArchiveFlow.RunAsync(this, _clientDb, client))
                        await LoadClientsAsync();
                })
        ], LoadClientsAsync,
        editAction: () => new LeadFormFlow(this, _clientDb, _username, LoadClientsAsync)
            .ShowAsync(client));
        _selectionBar.ConfigureCard(card, client);
        return card;
    }

    private Button CreateBoardActionButton(
        string text,
        string textColor,
        Func<Task> action,
        string backgroundColor = "#424242")
    {
        var button = new Button
        {
            Text = text,
            FontSize = 10,
            HeightRequest = 28,
            Padding = new Thickness(7, 0),
            BackgroundColor = Color.FromArgb(backgroundColor),
            TextColor = Color.FromArgb(textColor),
            CornerRadius = 6
        };
        button.Clicked += async (_, _) =>
        {
            if (_isActionRunning) return;
            _isActionRunning = true;
            try
            {
                await action();
            }
            finally
            {
                _isActionRunning = false;
            }
        };
        return button;
    }

    protected override void ApplyLocalizedStrings()
    {
        Title = AppStrings.ExpiredClients;
        _searchEntry.Placeholder = AppStrings.SearchPlaceholder;
        _selectionBar.ApplyLocalizedStrings();
        _viewControls.ApplyLocalizedStrings();
        ApplySearchFilter();
    }
}
