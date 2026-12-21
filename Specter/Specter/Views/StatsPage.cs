using Specter.Models;
using Specter.Services;

namespace Specter.Views;

public class StatsPage : LocalizedContentPage
{
    private readonly ClientDatabaseService _clientDb;
    private readonly string _username;
    private readonly VerticalStackLayout _contentLayout;
    private List<Client>? _clients;
    private List<SaleRecord> _sales = new();
    private Dictionary<int, string> _conductNames = new();

    public StatsPage(ClientDatabaseService clientDb, string username)
    {
        _clientDb = clientDb;
        _username = username;
        BackgroundColor = Color.FromArgb("#1A1A2E");

        _contentLayout = new VerticalStackLayout
        {
            Padding = new Thickness(20),
            Spacing = 16
        };

        Content = new ScrollView
        {
            Content = _contentLayout
        };
        Title = AppStrings.StatsTitle;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (!await WaitForAppearingNavigationAsync()) return;
        _clients = await _clientDb.GetArchivedClientsAsync(_username);
        await LoadSaleConductsAsync();
        RenderStats(_clients);
    }

    internal override async Task RefreshAfterSyncAsync()
    {
        await base.RefreshAfterSyncAsync();
        _clients = await _clientDb.GetArchivedClientsAsync(_username);
        await LoadSaleConductsAsync();
        RenderStats(_clients);
    }

    private async Task LoadSaleConductsAsync()
    {
        var sales = new SalesService(_clientDb);
        _sales = await sales.GetMonthAsync(_username, null);
        _conductNames = (await sales.GetConductsAsync(_username)).ToDictionary(x => x.Id, x => x.Name);
    }

    private void RenderStats(List<Client> clients)
    {
        Title = AppStrings.StatsTitle;
        _contentLayout.Children.Clear();

        int total = clients.Count;
        var decidedClients = clients.Where(client =>
        {
            string outcome = AppStrings.NormalizeArchiveOutcome(client.ArchiveOutcome);
            return outcome != ArchiveOutcomeValues.AutoNoContact &&
                outcome != ArchiveOutcomeValues.Unknown;
        }).ToList();
        int sold = decidedClients.Count(IsSold);
        int truePositives = decidedClients.Count(client => IsPredictedSale(client) && IsSold(client));
        int falsePositives = decidedClients.Count(client => IsPredictedSale(client) && !IsSold(client));
        int trueNegatives = decidedClients.Count(client => !IsPredictedSale(client) && !IsSold(client));
        int falseNegatives = decidedClients.Count(client => !IsPredictedSale(client) && IsSold(client));
        int correctPredictions = truePositives + trueNegatives;

        _contentLayout.Children.Add(CreateSectionTitle(
            AppStrings.OverallStats));

        var overallGrid = CreateStatsGrid();
        AddStatRow(overallGrid, AppStrings.TotalArchivedLeads, total.ToString());
        AddStatRow(overallGrid, AppStrings.TotalSold, $"{sold} ({Percent(sold, decidedClients.Count)})");
        AddStatRow(overallGrid, AppStrings.Accuracy, Percent(correctPredictions, decidedClients.Count));
        AddStatRow(overallGrid, AppStrings.TruePositives, truePositives.ToString());
        AddStatRow(overallGrid, AppStrings.FalsePositives, falsePositives.ToString());
        AddStatRow(overallGrid, AppStrings.TrueNegatives, trueNegatives.ToString());
        AddStatRow(overallGrid, AppStrings.FalseNegatives, falseNegatives.ToString());
        _contentLayout.Children.Add(overallGrid);

        var monthlyGroups = clients
            .Where(client => client.ArchivedAt.HasValue)
            .GroupBy(client => new
            {
                client.ArchivedAt!.Value.Year,
                client.ArchivedAt.Value.Month
            })
            .OrderByDescending(group => group.Key.Year)
            .ThenByDescending(group => group.Key.Month)
            .ToList();

        if (monthlyGroups.Count > 0)
        {
            _contentLayout.Children.Add(CreateSectionTitle(
                AppStrings.MonthlyBreakdown));

            foreach (var monthGroup in monthlyGroups)
            {
                var monthClients = monthGroup.Where(client =>
                {
                    string outcome = AppStrings.NormalizeArchiveOutcome(client.ArchiveOutcome);
                    return outcome != ArchiveOutcomeValues.AutoNoContact &&
                        outcome != ArchiveOutcomeValues.Unknown;
                }).ToList();
                int monthSold = monthClients.Count(IsSold);
                int monthNotSold = monthClients.Count - monthSold;
                var monthDate = new DateTime(
                    monthGroup.Key.Year,
                    monthGroup.Key.Month,
                    1);
                var monthCulture = AppStrings.Language == AppLanguage.English
                    ? System.Globalization.CultureInfo.GetCultureInfo("en-US")
                    : System.Globalization.CultureInfo.GetCultureInfo("he-IL");
                string monthName = $"{monthDate.ToString("MMMM", monthCulture)} " +
                    AppLayout.FixedText(monthDate.Year);

                _contentLayout.Children.Add(new Label
                {
                    Text = monthName,
                    FontSize = 16,
                    FontAttributes = FontAttributes.Bold,
                    TextColor = Color.FromArgb("#90CAF9")
                });

                var monthGrid = CreateStatsGrid();
                AddStatRow(monthGrid, AppStrings.Sold, monthSold.ToString());
                AddStatRow(monthGrid, AppStrings.NotSold, monthNotSold.ToString());
                _contentLayout.Children.Add(monthGrid);

                var conducts = _sales
                    .Where(sale => sale.Sale.ArchivedClientId.HasValue &&
                        sale.Sale.Date.Year == monthDate.Year && sale.Sale.Date.Month == monthDate.Month)
                    .SelectMany(sale => sale.ConductIds)
                    .GroupBy(id => id)
                    .Where(group => _conductNames.ContainsKey(group.Key))
                    .Select(group => new { Name = _conductNames[group.Key], Count = group.Count() })
                    .OrderByDescending(item => item.Count)
                    .ThenBy(item => item.Name, StringComparer.OrdinalIgnoreCase)
                    .ToList();

                if (conducts.Count > 0)
                {
                    _contentLayout.Children.Add(new Label
                    {
                        Text = AppStrings.SaleConductsLabel,
                        FontSize = 14,
                        FontAttributes = FontAttributes.Bold,
                        TextColor = Color.FromArgb("#4CAF50"),
                        Margin = new Thickness(0, 4, 0, 0)
                    });
                    foreach (var conduct in conducts)
                    {
                        _contentLayout.Children.Add(new Label
                        {
                            Text = $"{conduct.Name}: {conduct.Count}",
                            FontSize = 13,
                            TextColor = Colors.White,
                            Margin = new Thickness(12, 0)
                        });
                    }
                }
            }
        }

        _contentLayout.Children.Add(CreateSectionTitle(
            AppStrings.PerRangeBreakdown));

        var rangeGrid = CreateStatsGrid();
        var ranges = new (int Minimum, int Maximum)[]
        {
            (0, 9),
            (10, 19),
            (20, 29),
            (30, 39),
            (40, 49),
            (50, 59),
            (60, 69),
            (70, 79),
            (80, 89),
            (90, 100)
        };

        foreach (var range in ranges)
        {
            var clientsInRange = decidedClients.Where(client =>
                client.ClosingChance >= range.Minimum &&
                client.ClosingChance <= range.Maximum).ToList();
            if (clientsInRange.Count == 0) continue;

            int rangeSold = clientsInRange.Count(IsSold);
            int rangeCorrect = clientsInRange.Count(client =>
                IsPredictedSale(client) == IsSold(client));
            string rangeLabel = AppLayout.FixedText(
                $"{range.Minimum}–{range.Maximum}%");
            string rangeValue = AppStrings.RangeStats(
                clientsInRange.Count,
                rangeSold,
                Percent(rangeSold, clientsInRange.Count),
                Percent(rangeCorrect, clientsInRange.Count));
            AddStatRow(rangeGrid, rangeLabel, rangeValue);
        }

        _contentLayout.Children.Add(rangeGrid);
    }

    private static Grid CreateStatsGrid() => new()
    {
        ColumnSpacing = 16,
        RowSpacing = 10,
        ColumnDefinitions =
        {
            new ColumnDefinition(GridLength.Auto),
            new ColumnDefinition(GridLength.Star)
        }
    };

    private static Label CreateSectionTitle(string text) => new()
    {
        Text = text,
        FontSize = 20,
        FontAttributes = FontAttributes.Bold,
        TextColor = Color.FromArgb("#1565C0")
    };

    private static void AddStatRow(Grid grid, string label, string value)
    {
        int row = grid.RowDefinitions.Count;
        grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
        grid.Add(new Label
        {
            Text = label,
            TextColor = Colors.White,
            VerticalTextAlignment = TextAlignment.Center
        }, 0, row);
        grid.Add(new Label
        {
            Text = value,
            TextColor = Colors.White,
            FontAttributes = FontAttributes.Bold,
            HorizontalTextAlignment = TextAlignment.End,
            VerticalTextAlignment = TextAlignment.Center
        }, 1, row);
    }

    private static bool IsPredictedSale(Client client) => client.ClosingChance >= 50;

    private static bool IsSold(Client client) => AppStrings.IsSoldArchiveOutcome(client.ArchiveOutcome);

    protected override void ApplyLocalizedStrings()
    {
        Title = AppStrings.StatsTitle;
        if (_clients != null)
            RenderStats(_clients);
    }

    private static string Percent(int count, int total) =>
        AppLayout.FixedText(
            total == 0 ? "0%" : $"{count * 100.0 / total:0.#}%");
}
