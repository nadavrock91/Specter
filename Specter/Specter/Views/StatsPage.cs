using Specter.Models;
using Specter.Services;

namespace Specter.Views;

public class StatsPage : ContentPage
{
    private readonly ClientDatabaseService _clientDb;
    private readonly string _username;
    private readonly VerticalStackLayout _contentLayout;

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
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        var archivedClients = await _clientDb.GetArchivedClientsAsync(_username);
        RenderStats(archivedClients.Where(client =>
            !string.IsNullOrEmpty(client.ArchiveOutcome)).ToList());
    }

    private void RenderStats(List<Client> clients)
    {
        bool isEnglish = AppStrings.Language == AppLanguage.English;
        Title = isEnglish ? "Stats" : "סטטיסטיקות";
        _contentLayout.Children.Clear();

        int total = clients.Count;
        int sold = clients.Count(IsSold);
        int truePositives = clients.Count(client => IsPredictedSale(client) && IsSold(client));
        int falsePositives = clients.Count(client => IsPredictedSale(client) && !IsSold(client));
        int trueNegatives = clients.Count(client => !IsPredictedSale(client) && !IsSold(client));
        int falseNegatives = clients.Count(client => !IsPredictedSale(client) && IsSold(client));
        int correctPredictions = truePositives + trueNegatives;

        _contentLayout.Children.Add(CreateSectionTitle(
            isEnglish ? "Overall Stats" : "סטטיסטיקה כללית"));

        var overallGrid = CreateStatsGrid();
        AddStatRow(overallGrid, isEnglish ? "Total archived leads" : "סך הלידים בארכיון", total.ToString());
        AddStatRow(overallGrid, isEnglish ? "Total sold" : "סך המכירות", $"{sold} ({Percent(sold, total)})");
        AddStatRow(overallGrid, isEnglish ? "Accuracy" : "דיוק", Percent(correctPredictions, total));
        AddStatRow(overallGrid, isEnglish ? "True positives" : "חיוביים אמיתיים", truePositives.ToString());
        AddStatRow(overallGrid, isEnglish ? "False positives" : "חיוביים שגויים", falsePositives.ToString());
        AddStatRow(overallGrid, isEnglish ? "True negatives" : "שליליים אמיתיים", trueNegatives.ToString());
        AddStatRow(overallGrid, isEnglish ? "False negatives" : "שליליים שגויים", falseNegatives.ToString());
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
                isEnglish ? "Monthly Breakdown" : "פירוט חודשי"));

            foreach (var monthGroup in monthlyGroups)
            {
                var monthClients = monthGroup.ToList();
                int monthSold = monthClients.Count(IsSold);
                int monthNotSold = monthClients.Count - monthSold;
                string monthName = new DateTime(
                    monthGroup.Key.Year,
                    monthGroup.Key.Month,
                    1).ToString("MMMM yyyy");

                _contentLayout.Children.Add(new Label
                {
                    Text = monthName,
                    FontSize = 16,
                    FontAttributes = FontAttributes.Bold,
                    TextColor = Color.FromArgb("#90CAF9")
                });

                var monthGrid = CreateStatsGrid();
                AddStatRow(monthGrid, isEnglish ? "Sold" : "נמכר", monthSold.ToString());
                AddStatRow(monthGrid, isEnglish ? "Not sold" : "לא נמכר", monthNotSold.ToString());
                _contentLayout.Children.Add(monthGrid);

                var conducts = monthClients
                    .Where(client => IsSold(client) && !string.IsNullOrWhiteSpace(client.SaleConducs))
                    .SelectMany(client => client.SaleConducs
                        .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                    .Where(conduct => conduct.Length > 0)
                    .GroupBy(conduct => conduct, StringComparer.OrdinalIgnoreCase)
                    .Select(group => new { Name = group.First(), Count = group.Count() })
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
                            Margin = new Thickness(12, 0, 0, 0)
                        });
                    }
                }
            }
        }

        _contentLayout.Children.Add(CreateSectionTitle(
            isEnglish ? "Per-Range Breakdown" : "פירוט לפי טווח"));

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
            var clientsInRange = clients.Where(client =>
                client.ClosingChance >= range.Minimum &&
                client.ClosingChance <= range.Maximum).ToList();
            if (clientsInRange.Count == 0) continue;

            int rangeSold = clientsInRange.Count(IsSold);
            int rangeCorrect = clientsInRange.Count(client =>
                IsPredictedSale(client) == IsSold(client));
            string rangeLabel = $"{range.Minimum}–{range.Maximum}%";
            string rangeValue = isEnglish
                ? $"Count: {clientsInRange.Count}  |  Sold: {rangeSold} ({Percent(rangeSold, clientsInRange.Count)})  |  Accuracy: {Percent(rangeCorrect, clientsInRange.Count)}"
                : $"כמות: {clientsInRange.Count}  |  נמכרו: {rangeSold} ({Percent(rangeSold, clientsInRange.Count)})  |  דיוק: {Percent(rangeCorrect, clientsInRange.Count)}";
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

    private static bool IsSold(Client client) => client.ArchiveOutcome == AppStrings.ArchiveOutcomeSold;

    private static string Percent(int count, int total) =>
        total == 0 ? "0%" : $"{count * 100.0 / total:0.#}%";
}
