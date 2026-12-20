using Specter.Models;
using Specter.Services;

namespace Specter.Views;

public sealed class LookoutLeadPickerPage : LocalizedContentPage
{
    protected override bool ShowSharedToolbar => false;

    private readonly ClientDatabaseService _clientDb;
    private readonly string _username;
    private readonly Lookout _lookout;
    private readonly Entry _searchEntry;
    private readonly Label _noteLabel;
    private readonly Entry _noteEntry;
    private readonly VerticalStackLayout _list = new() { Spacing = 10 };
    private readonly Button _confirmButton;
    private readonly Button _cancelButton;
    private readonly HashSet<int> _selectedClientIds = new();
    private readonly TaskCompletionSource<bool> _resultSource = new();
    private List<Client> _clients = new();
    private Dictionary<int, Lookout> _lookoutsById = new();
    private bool _isCompleting;

    private LookoutLeadPickerPage(
        ClientDatabaseService clientDb,
        string username,
        Lookout lookout)
    {
        _clientDb = clientDb;
        _username = username;
        _lookout = lookout;
        BackgroundColor = Color.FromArgb("#1A1A2E");

        _searchEntry = new Entry
        {
            TextColor = Colors.White,
            PlaceholderColor = Color.FromArgb("#888888"),
            BackgroundColor = Color.FromArgb("#2A2A3E")
        };
        _searchEntry.TextChanged += (_, _) => Render();

        _noteLabel = new Label
        {
            TextColor = Color.FromArgb("#CCCCCC"),
            FontSize = 13
        };
        _noteEntry = new Entry
        {
            TextColor = Colors.White,
            PlaceholderColor = Color.FromArgb("#888888"),
            BackgroundColor = Color.FromArgb("#2A2A3E")
        };

        _confirmButton = CreateActionButton("#1565C0");
        _confirmButton.Clicked += async (_, _) => await CompleteAsync(confirm: true);
        _cancelButton = CreateActionButton("#424242");
        _cancelButton.Clicked += async (_, _) => await CompleteAsync(confirm: false);

        var actions = new Grid
        {
            ColumnSpacing = 10,
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Star)
            }
        };
        actions.Add(_cancelButton, 0, 0);
        actions.Add(_confirmButton, 1, 0);

        var pageGrid = new Grid
        {
            Padding = new Thickness(16),
            RowSpacing = 10,
            RowDefinitions =
            {
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Star),
                new RowDefinition(GridLength.Auto)
            }
        };
        pageGrid.Add(_searchEntry, 0, 0);
        pageGrid.Add(_noteLabel, 0, 1);
        pageGrid.Add(_noteEntry, 0, 2);
        pageGrid.Add(new ScrollView { Content = _list }, 0, 3);
        pageGrid.Add(actions, 0, 4);
        Content = pageGrid;

        NavigatedFrom += (_, _) =>
        {
            if (!_isCompleting)
                _resultSource.TrySetResult(false);
        };
        ApplyLocalizedStrings();
    }

    public static async Task<bool> PickAsync(
        INavigation navigation,
        ClientDatabaseService clientDb,
        string username,
        Lookout lookout)
    {
        var page = new LookoutLeadPickerPage(clientDb, username, lookout);
        await DiagnosticNavigation.PushAsync(navigation, page);
        return await page._resultSource.Task;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (!await WaitForAppearingNavigationAsync()) return;
        _clients = await _clientDb.GetLookoutPickerClientsAsync(
            _lookout.Id, _username);
        _lookoutsById = (await _clientDb.GetLookoutsAsync(_username))
            .ToDictionary(candidate => candidate.Id);
        Render();
    }

    private void Render()
    {
        _list.Children.Clear();
        var visibleClients = _clients
            .Where(client => ObjectionSearch.MatchesAny(
                _searchEntry.Text,
                client.Name,
                client.Title,
                client.PhoneNumber,
                client.ClientNumber,
                client.Notes))
            .ToList();

        if (visibleClients.Count == 0)
        {
            _list.Children.Add(new Label
            {
                Text = _clients.Count == 0
                    ? AppStrings.NoLeadsAvailableForLookout
                    : AppStrings.NoMatchingLeads,
                TextColor = Color.FromArgb("#AAAAAA"),
                HorizontalOptions = LayoutOptions.Center
            });
        }
        else
        {
            foreach (var client in visibleClients)
                _list.Children.Add(CreateClientCard(client));
        }

        UpdateConfirmState();
    }

    private View CreateClientCard(Client client)
    {
        var checkBox = new CheckBox
        {
            IsChecked = _selectedClientIds.Contains(client.Id),
            VerticalOptions = LayoutOptions.Center
        };
        checkBox.CheckedChanged += (_, args) =>
        {
            if (args.Value)
                _selectedClientIds.Add(client.Id);
            else
                _selectedClientIds.Remove(client.Id);
            UpdateConfirmState();
        };

        var details = new VerticalStackLayout { Spacing = 3 };
        details.Children.Add(new MustCallBadge(client));
        if (!string.IsNullOrWhiteSpace(client.Title))
        {
            details.Children.Add(new Label
            {
                Text = client.Title,
                TextColor = Colors.White,
                FontAttributes = FontAttributes.Bold,
                FontSize = 16
            });
        }
        details.Children.Add(new Label
        {
            Text = AppStrings.PrivacyMode ? AppStrings.Mask(client.Name) : client.Name,
            TextColor = Colors.White
        });
        if (!string.IsNullOrWhiteSpace(client.PhoneNumber))
        {
            details.Children.Add(AppLayout.KeepLeftToRight(new Label
            {
                Text = AppStrings.PrivacyMode
                    ? AppStrings.Mask(client.PhoneNumber)
                    : client.PhoneNumber,
                TextColor = Color.FromArgb("#90CAF9")
            }));
        }
        if (!string.IsNullOrWhiteSpace(client.ClientNumber))
        {
            details.Children.Add(AppLayout.KeepLeftToRight(new Label
            {
                Text = AppStrings.PrivacyMode
                    ? AppStrings.Mask(client.ClientNumber)
                    : client.ClientNumber,
                TextColor = Color.FromArgb("#CCCCCC")
            }));
        }
        if (!string.IsNullOrWhiteSpace(client.Notes))
        {
            details.Children.Add(new Label
            {
                Text = client.Notes,
                TextColor = Color.FromArgb("#CCCCCC"),
                LineBreakMode = LineBreakMode.WordWrap
            });
        }
        details.Children.Add(new Label
        {
            Text = GetStatusText(client),
            TextColor = client.LookoutId.HasValue
                ? Color.FromArgb("#FFD54F")
                : client.IsExpired
                    ? Color.FromArgb("#EF9A9A")
                    : Color.FromArgb("#A5D6A7"),
            FontAttributes = FontAttributes.Bold,
            FontSize = 12
        });

        var cardGrid = new Grid
        {
            ColumnSpacing = 10,
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Auto),
                new ColumnDefinition(GridLength.Star)
            }
        };
        cardGrid.Add(checkBox, 0, 0);
        cardGrid.Add(details, 1, 0);
        var card = new Frame
        {
            BackgroundColor = Color.FromArgb("#24243A"),
            BorderColor = Color.FromArgb("#424242"),
            CornerRadius = 8,
            Padding = new Thickness(10),
            HasShadow = false,
            Content = cardGrid
        };
        MustCallVisuals.ApplyCard(card, client);
        return card;
    }

    private string GetStatusText(Client client)
    {
        if (client.LookoutId is int lookoutId &&
            _lookoutsById.TryGetValue(lookoutId, out var lookout))
        {
            return AppStrings.LeadInLookout(lookout.Name);
        }

        return client.IsExpired
            ? AppStrings.ExpiredLeadStatus
            : AppStrings.ActiveLeadStatus;
    }

    private void UpdateConfirmState()
    {
        _confirmButton.IsEnabled = !_isCompleting && _selectedClientIds.Count > 0;
        _confirmButton.Opacity = _confirmButton.IsEnabled ? 1 : 0.6;
    }

    private async Task CompleteAsync(bool confirm)
    {
        if (_isCompleting || _resultSource.Task.IsCompleted)
            return;
        if (confirm && _selectedClientIds.Count == 0)
            return;

        _isCompleting = true;
        _confirmButton.IsEnabled = false;
        _cancelButton.IsEnabled = false;
        try
        {
            bool added = false;
            if (confirm)
            {
                int changed = await _clientDb.PutClientsInLookoutAsync(
                    _selectedClientIds,
                    _username,
                    _lookout.Id,
                    _noteEntry.Text ?? "");
                added = changed > 0;
            }

            await DiagnosticNavigation.PopAsync(Navigation);
            _resultSource.TrySetResult(added);
        }
        catch
        {
            _isCompleting = false;
            _cancelButton.IsEnabled = true;
            UpdateConfirmState();
            throw;
        }
    }

    protected override void ApplyLocalizedStrings()
    {
        Title = AppStrings.AddLeadsToLookoutTitle;
        _searchEntry.Placeholder = AppStrings.SearchLookoutLeadsPlaceholder;
        _noteLabel.Text = AppStrings.SelectedLeadsNote;
        _noteEntry.Placeholder = AppStrings.LookoutNotePlaceholder;
        _confirmButton.Text = AppStrings.AddSelectedLeads;
        _cancelButton.Text = AppStrings.Cancel;
        Render();
    }

    private static Button CreateActionButton(string backgroundColor) => new()
    {
        BackgroundColor = Color.FromArgb(backgroundColor),
        TextColor = Colors.White,
        CornerRadius = 8,
        HeightRequest = 46,
        FontAttributes = FontAttributes.Bold
    };
}
