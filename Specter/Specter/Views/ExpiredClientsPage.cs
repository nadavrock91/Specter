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
    private readonly LeadSelectionBar _selectionBar;
    private List<Client> _clients = new();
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

        var contentGrid = new Grid
        {
            Padding = new Thickness(16),
            RowSpacing = 12,
            RowDefinitions =
            {
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Star)
            }
        };
        contentGrid.Add(_searchEntry, 0, 0);
        contentGrid.Add(_selectionBar, 0, 1);
        contentGrid.Add(new ScrollView { Content = _listLayout }, 0, 2);
        Content = contentGrid;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await LoadClientsAsync();
    }

    private async Task LoadClientsAsync()
    {
        _clients = await _clientDb.GetExpiredClientsAsync(_username);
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
                    new Label
                    {
                        Text = AppStrings.PrivacyMode
                            ? AppStrings.Mask(client.PhoneNumber)
                            : client.PhoneNumber,
                        TextColor = Color.FromArgb("#90CAF9")
                    },
                    new Label
                    {
                        Text = client.ClientNumber,
                        TextColor = Color.FromArgb("#CCCCCC")
                    },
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
                    new HorizontalStackLayout
                    {
                        Spacing = 8,
                        HorizontalOptions = LayoutOptions.End,
                        Children = { postponeButton, lookoutButton, archiveButton }
                    }
                }
            };

            if (_selectionBar.IsSelectionMode)
            {
                cardContent.Children.RemoveAt(cardContent.Children.Count - 1);
                cardContent.Children.Insert(
                    0,
                    _selectionBar.CreateSelectionCheckBox(client));
            }

            _listLayout.Children.Add(new Frame
            {
                BackgroundColor = Color.FromArgb("#2A2A3E"),
                CornerRadius = 8,
                Padding = new Thickness(12),
                HasShadow = false,
                Content = cardContent
            });
        }
    }

    protected override void ApplyLocalizedStrings()
    {
        Title = AppStrings.ExpiredClients;
        _searchEntry.Placeholder = AppStrings.SearchPlaceholder;
        _selectionBar.ApplyLocalizedStrings();
        RenderList(_clients);
    }
}
