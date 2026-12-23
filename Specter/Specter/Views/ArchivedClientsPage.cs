using Specter.Models;
using Specter.Services;

namespace Specter.Views;

public class ArchivedClientsPage : LocalizedContentPage
{
    private readonly ClientDatabaseService _clientDb;
    private readonly string _username;
    private readonly Entry _searchEntry;
    private readonly VerticalStackLayout _listLayout;
    private readonly LeadFormFlow _leadForm;
    private List<Client> _clients = new();

    public ArchivedClientsPage(ClientDatabaseService clientDb, string username)
    {
        _clientDb = clientDb;
        _username = username;
        _leadForm = new LeadFormFlow(this, clientDb, username, LoadClientsAsync, LeadFormMode.Archived);

        Title = AppStrings.ArchivedClients;
        BackgroundColor = Color.FromArgb("#1A1A2E");

        _searchEntry = new Entry
        {
            Placeholder = AppStrings.SearchPlaceholder,
            BackgroundColor = Color.FromArgb("#2A2A3E"),
            TextColor = Colors.White,
            PlaceholderColor = Color.FromArgb("#888")
        };
        _searchEntry.TextChanged += OnSearchChanged;

        _listLayout = new VerticalStackLayout { Spacing = 10 };

        var contentGrid = new Grid
        {
            Padding = new Thickness(16),
            RowSpacing = 12,
            RowDefinitions =
            {
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Star)
            }
        };
        contentGrid.Add(_searchEntry, 0, 0);
        contentGrid.Add(new ScrollView { Content = _listLayout }, 0, 1);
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
        _clients = await _clientDb.GetArchivedClientsAsync(_username);
        ApplySearchFilter();
    }

    private void OnSearchChanged(object? sender, TextChangedEventArgs e)
    {
        ApplySearchFilter();
    }

    private void ApplySearchFilter()
    {
        string query = _searchEntry.Text?.Trim() ?? "";
        if (query.Length == 0)
        {
            RenderList(_clients);
            return;
        }

        RenderList(_clients.Where(client =>
            client.Name.Contains(query, StringComparison.OrdinalIgnoreCase) ||
            client.Title.Contains(query, StringComparison.OrdinalIgnoreCase))
            .ToList());
    }

    private void RenderList(List<Client> clients)
    {
        _listLayout.Children.Clear();

        foreach (var client in clients)
        {
            var cardContent = new VerticalStackLayout
            {
                Spacing = 5,
                Children =
                {
                    new MustCallBadge(client),
                    new LeadLabelControl(client, LoadClientsAsync),
                    new Label
                    {
                        Text = $"{AppStrings.ArchivedOn} {AppLayout.FixedText(client.ArchivedAt?.ToString("dd/MM/yyyy"))}",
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
                    new Label { Text = AppStrings.PrivacyMode ? AppStrings.Mask(client.Name) : client.Name, TextColor = Colors.White },
                    AppLayout.KeepLeftToRight(new Label { Text = AppStrings.PrivacyMode ? AppStrings.Mask(client.PhoneNumber) : client.PhoneNumber, TextColor = Color.FromArgb("#90CAF9") }),
                    new Label { Text = client.Notes, TextColor = Color.FromArgb("#CCCCCC") },
                    new Label
                    {
                        Text = AppStrings.GetArchiveOutcomeDisplay(client.ArchiveOutcome),
                TextColor = client.ArchiveOutcome == ArchiveOutcomeValues.AutoNoContact
                            ? Color.FromArgb("#90CAF9")
                            : AppStrings.IsSoldArchiveOutcome(client.ArchiveOutcome)
                            ? Color.FromArgb("#4CAF50")
                    : AppStrings.IsSoldByAnotherArchiveOutcome(client.ArchiveOutcome)
                                ? Color.FromArgb("#29B6F6")
                                : Color.FromArgb("#EF5350"),
                        FontSize = 13,
                        FontAttributes = FontAttributes.Bold
                    }
                }
            };

            var editButton = new Button { Text = AppStrings.EditClientTitle, FontSize = 11,
                HeightRequest = 30, BackgroundColor = Color.FromArgb("#1565C0"),
                TextColor = Colors.White, CornerRadius = 6, HorizontalOptions = LayoutOptions.End };
            editButton.Clicked += async (_, _) => await _leadForm.ShowAsync(client);
            cardContent.Children.Add(editButton);

            var outcomeButton = new Button { Text = AppStrings.ChangeArchiveOutcome,
                FontSize = 11, HeightRequest = 30, BackgroundColor = Color.FromArgb("#424242"),
                TextColor = Colors.White, CornerRadius = 6, HorizontalOptions = LayoutOptions.End };
            outcomeButton.Clicked += async (_, _) =>
            {
                var choice = await ArchiveFlow.ChooseOutcomeAsync(this, _clientDb, client,
                    AppStrings.ChangeArchiveOutcome);
                if (choice == null || choice.Outcome == AppStrings.NormalizeArchiveOutcome(client.ArchiveOutcome)) return;
                bool keepSale = false;
                if (AppStrings.IsSoldArchiveOutcome(client.ArchiveOutcome))
                {
                    var linked = await new SalesService(_clientDb).GetArchivedAsync(_username, client.Id);
                    if (linked != null)
                    {
                        string? action = await DisplayActionSheet(AppStrings.LinkedSaleQuestion,
                            AppStrings.Cancel, null, AppStrings.DeleteLinkedSale, AppStrings.KeepUnlinkedSale);
                        if (action == null || action == AppStrings.Cancel) return;
                        keepSale = action == AppStrings.KeepUnlinkedSale;
                    }
                }
                outcomeButton.IsEnabled = false;
                try
                {
                    await _clientDb.ChangeArchivedOutcomeAsync(_username, client.Id, choice.Outcome,
                        keepSale, choice.SaleSelection?.TypeIds, choice.SaleSelection?.ConductIds);
                    await LoadClientsAsync();
                }
                catch (Exception ex)
                {
                    await DisplayAlert(AppStrings.Error, ex.Message, AppStrings.Ok);
                }
                finally { outcomeButton.IsEnabled = true; }
            };
            cardContent.Children.Add(outcomeButton);

            if (AppStrings.IsSoldArchiveOutcome(client.ArchiveOutcome))
            {
                var saleButton = new Button { Text = AppStrings.ViewLinkedSale,
                    FontSize = 11, HeightRequest = 30, BackgroundColor = Color.FromArgb("#424242"),
                    TextColor = Colors.White, CornerRadius = 6, HorizontalOptions = LayoutOptions.End };
                saleButton.Clicked += async (_, _) =>
                {
                    var linked = await new SalesService(_clientDb).GetArchivedAsync(_username, client.Id);
                    if (linked != null)
                        await DiagnosticNavigation.PushAsync(Navigation,
                            new SaleDetailPage(_clientDb, _username, linked.Sale.Id));
                };
                cardContent.Children.Add(saleButton);
            }

            var restoreButton = new Button
            {
                Text = AppStrings.Restore,
                FontSize = 11,
                HeightRequest = 30,
                BackgroundColor = Color.FromArgb("#1565C0"),
                TextColor = Colors.White,
                CornerRadius = 6,
                HorizontalOptions = LayoutOptions.End
            };
            restoreButton.Clicked += async (_, _) =>
            {
                DateTime? followUpDate = await FollowUpDatePickerPage.PickAsync(
                    Navigation,
                    () => AppStrings.RestoreFollowUpDate);
                if (followUpDate == null) return;

                restoreButton.IsEnabled = false;
                try
                {
                    await _clientDb.RestoreClientAsync(client.Id, _username, followUpDate.Value);
                    await LoadClientsAsync();
                }
                finally
                {
                    restoreButton.IsEnabled = true;
                }
            };
            cardContent.Children.Add(restoreButton);

            var card = new Frame
            {
                BackgroundColor = Color.FromArgb("#2A2A3E"),
                CornerRadius = 8,
                Padding = new Thickness(12),
                HasShadow = false,
                Content = cardContent
            };
            MustCallVisuals.ApplyCard(card, client);
            _listLayout.Children.Add(card);
        }
    }

    protected override void ApplyLocalizedStrings()
    {
        Title = AppStrings.ArchivedClients;
        _searchEntry.Placeholder = AppStrings.SearchPlaceholder;
        ApplySearchFilter();
    }
}
