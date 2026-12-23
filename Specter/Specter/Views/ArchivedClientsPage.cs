using Microsoft.Maui.Layouts;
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

        _listLayout = new VerticalStackLayout { Spacing = 5 };

        var contentGrid = new Grid
        {
            Padding = new Thickness(12, 8),
            RowSpacing = 8,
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
            string title = string.IsNullOrWhiteSpace(client.Title)
                ? (AppStrings.PrivacyMode ? AppStrings.Mask(client.Name) : client.Name)
                : client.Title;
            string notes = string.Equals(client.Notes?.Trim(), client.Title?.Trim(),
                StringComparison.OrdinalIgnoreCase) ? "" : client.Notes ?? "";
            string phone = AppStrings.PrivacyMode ? AppStrings.Mask(client.PhoneNumber) : client.PhoneNumber;
            string number = AppStrings.PrivacyMode ? AppStrings.Mask(client.ClientNumber) : client.ClientNumber;
            string details = AppStrings.ArchivedCardDetails(phone, number, notes);
            var titleLabel = new Label { Text = title, TextColor = Colors.White,
                FontSize = 14, FontAttributes = FontAttributes.Bold, MaxLines = 1,
                LineBreakMode = LineBreakMode.TailTruncation,
                VerticalTextAlignment = TextAlignment.Center };
            var outcomeBadge = new Label
            {
                Text = AppStrings.GetArchiveOutcomeDisplay(client.ArchiveOutcome),
                FontSize = 10, FontAttributes = FontAttributes.Bold, MaxLines = 1,
                LineBreakMode = LineBreakMode.TailTruncation,
                MaximumWidthRequest = 125,
                Padding = new Thickness(5, 2),
                BackgroundColor = Color.FromArgb(AppStrings.NormalizeArchiveOutcome(client.ArchiveOutcome) switch
                {
                    ArchiveOutcomeValues.Sold => "#C8E6C9",
                    ArchiveOutcomeValues.SoldByAnother => "#B3E5FC",
                    ArchiveOutcomeValues.AutoNoContact => "#BBDEFB",
                    ArchiveOutcomeValues.NotSold => "#FFCDD2",
                    ArchiveOutcomeValues.NotALead => "#FFE0B2",
                    _ => "#E0E0E0"
                }),
                TextColor = Color.FromArgb("#192B18"),
                VerticalTextAlignment = TextAlignment.Center
            };
            var dateLabel = AppLayout.KeepLeftToRight(new Label
            {
                Text = AppLayout.FixedText(client.ArchivedAt?.ToString("dd/MM")),
                TextColor = Color.FromArgb("#AAAAAA"), FontSize = 11,
                MaxLines = 1, IsVisible = client.ArchivedAt.HasValue,
                VerticalTextAlignment = TextAlignment.Center
            });
            var heading = new Grid { ColumnSpacing = 5, ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Auto),
                new ColumnDefinition(GridLength.Auto)
            } };
            heading.Add(titleLabel, 0, 0);
            heading.Add(outcomeBadge, 1, 0);
            heading.Add(dateLabel, 2, 0);
            var actionRow = new FlexLayout { Direction = FlexDirection.Row,
                Wrap = FlexWrap.Wrap, JustifyContent = FlexJustify.Start,
                AlignItems = FlexAlignItems.Center, HorizontalOptions = LayoutOptions.Fill };
            var cardContent = new VerticalStackLayout
            {
                Spacing = 3,
                Children =
                {
                    heading,
                    new Label { Text = details, IsVisible = details.Length > 0,
                        TextColor = Color.FromArgb("#CCCCCC"), FontSize = 11,
                        MaxLines = 1, LineBreakMode = LineBreakMode.TailTruncation },
                    actionRow
                }
            };

            var editButton = CompactAction(AppStrings.ArchivedCardEdit, "#1565C0");
            editButton.Clicked += async (_, _) => await _leadForm.ShowAsync(client);
            actionRow.Children.Add(editButton);

            var outcomeButton = CompactAction(AppStrings.ArchivedCardOutcome, "#424242");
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
            actionRow.Children.Add(outcomeButton);

            if (AppStrings.IsSoldArchiveOutcome(client.ArchiveOutcome))
            {
                var saleButton = CompactAction(AppStrings.ArchivedCardSale, "#424242");
                saleButton.Clicked += async (_, _) =>
                {
                    var linked = await new SalesService(_clientDb).GetArchivedAsync(_username, client.Id);
                    if (linked != null)
                        await DiagnosticNavigation.PushAsync(Navigation,
                            new SaleDetailPage(_clientDb, _username, linked.Sale.Id));
                };
                actionRow.Children.Add(saleButton);
            }

            var restoreButton = CompactAction(AppStrings.ArchivedCardRestore, "#1565C0");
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
            actionRow.Children.Add(restoreButton);
            var labelChip = new LeadLabelControl(client, LoadClientsAsync)
            {
                Margin = new Thickness(2, 0), MaximumWidthRequest = 140
            };
            actionRow.Children.Add(labelChip);

            var card = new Frame
            {
                BackgroundColor = Color.FromArgb("#2A2A3E"),
                BorderColor = Color.FromArgb("#424242"),
                CornerRadius = 8,
                Padding = new Thickness(8, 5),
                HasShadow = false,
                Content = cardContent
            };
            MustCallVisuals.ApplyCard(card, client);
            outcomeBadge.TextColor = Color.FromArgb("#192B18");
            _listLayout.Children.Add(card);
        }
    }

    private static Button CompactAction(string caption, string fill) => new()
    {
        Text = caption, FontSize = 10, HeightRequest = 27,
        Padding = new Thickness(7, 0), Margin = new Thickness(2, 0),
        BackgroundColor = Color.FromArgb(fill), TextColor = Colors.White,
        CornerRadius = 5, HorizontalOptions = LayoutOptions.Start
    };

    protected override void ApplyLocalizedStrings()
    {
        Title = AppStrings.ArchivedClients;
        _searchEntry.Placeholder = AppStrings.SearchPlaceholder;
        ApplySearchFilter();
    }
}
