using Specter.Models;
using Specter.Services;

namespace Specter.Views;

public sealed class SalesInsightsView : ContentView
{
    private static readonly string[] ConductPalette =
    [
        "SalesConductColor0", "SalesConductColor1", "SalesConductColor2", "SalesConductColor3",
        "SalesConductColor4", "SalesConductColor5", "SalesConductColor6", "SalesConductColor7"
    ];
    private static readonly string[] LeadPalette =
    [
        "SalesLeadColor0", "SalesLeadColor1", "SalesLeadColor2", "SalesLeadColor3",
        "SalesLeadColor4", "SalesLeadColor5", "SalesLeadColor6", "SalesLeadColor7"
    ];
    private readonly string _preferenceScope;
    private readonly Button _collapse = new() { Style = GetStyle("PointBreakdownToggleStyle") };
    private readonly Button _monthButton = new() { Style = GetStyle("PointBreakdownToggleStyle") };
    private readonly Button _yearButton = new() { Style = GetStyle("PointBreakdownToggleStyle") };
    private readonly VerticalStackLayout _body = new() { Spacing = 14 };
    private readonly VerticalStackLayout _conductChart = new() { Spacing = 6 };
    private readonly VerticalStackLayout _categoryChart = new() { Spacing = 6 };
    private readonly Label _heading = new() { Style = GetStyle("PointBreakdownNameStyle"), FontAttributes = FontAttributes.Bold };
    private IReadOnlyList<SaleRecord> _sales = [];
    private IReadOnlyDictionary<int, string> _conductNames = new Dictionary<int, string>();
    private IReadOnlyDictionary<int, string> _categoryNames = new Dictionary<int, string>();
    private IReadOnlyDictionary<int, int?> _leadCategories = new Dictionary<int, int?>();
    private DateTime _month = new(DateTime.Today.Year, DateTime.Today.Month, 1);
    private bool _expanded;
    private bool _last12;
    private bool _allConducts;
    private bool _allCategories;

    public SalesInsightsView(string username)
    {
        _preferenceScope = $"sales_insights_{username}";
        _expanded = Preferences.Get(_preferenceScope + "_expanded", true);
        _last12 = Preferences.Get(_preferenceScope + "_last12", false);
        _collapse.Clicked += (_, _) =>
        {
            _expanded = !_expanded;
            Preferences.Set(_preferenceScope + "_expanded", _expanded);
            Render();
        };
        _monthButton.Clicked += (_, _) => SelectPeriod(false);
        _yearButton.Clicked += (_, _) => SelectPeriod(true);
        var periods = new Grid { ColumnSpacing = 6,
            BackgroundColor = Color("PointBreakdownPanel"),
            ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Star) } };
        periods.Add(_monthButton, 0, 0);
        periods.Add(_yearButton, 1, 0);
        _body.Children.Add(periods);
        _body.Children.Add(new Frame { Style = GetStyle("PointBreakdownCardStyle"), Content = _conductChart });
        _body.Children.Add(new Frame { Style = GetStyle("PointBreakdownCardStyle"), Content = _categoryChart });
        var content = new VerticalStackLayout { Spacing = 6, Children = { _heading, _collapse, _body } };
        Content = new Frame { Style = GetStyle("PointBreakdownPanelStyle"), Content = content };
        Render();
    }

    public void SetData(DateTime month, IReadOnlyList<SaleRecord> sales,
        IReadOnlyDictionary<int, string> conductNames,
        IReadOnlyDictionary<int, string> categoryNames,
        IReadOnlyDictionary<int, int?> leadCategories)
    {
        _month = month;
        _sales = sales;
        _conductNames = conductNames;
        _categoryNames = categoryNames;
        _leadCategories = leadCategories;
        Render();
    }

    public void ApplyLocalizedStrings() => Render();

    private void SelectPeriod(bool last12)
    {
        _last12 = last12;
        Preferences.Set(_preferenceScope + "_last12", last12);
        _allConducts = false;
        _allCategories = false;
        Render();
    }

    private static Style GetStyle(string key) => (Style)Application.Current!.Resources[key];
    private static Color Color(string key) => (Color)Application.Current!.Resources[key];

    private void Render()
    {
        FlowDirection = AppLayout.CurrentFlowDirection;
        _heading.Text = AppStrings.SalesInsights;
        _collapse.Text = AppStrings.SalesInsightsExpand(_expanded);
        _body.IsVisible = _expanded;
        _monthButton.Text = AppStrings.SalesInsightsThisMonth;
        _yearButton.Text = AppStrings.SalesInsightsLast12Months;
        _monthButton.BackgroundColor = Color(_last12 ? "PointBreakdownTrack" : "PointRuleColor0");
        _yearButton.BackgroundColor = Color(_last12 ? "PointRuleColor0" : "PointBreakdownTrack");
        if (!_expanded) return;
        DateTime end = _month.AddMonths(1);
        DateTime start = _last12 ? _month.AddMonths(-11) : _month;
        var period = _sales.Where(x => x.Sale.Date >= start && x.Sale.Date < end).ToList();
        int total = period.Count;
        var conducts = period.SelectMany(x => x.ConductIds.Distinct())
            .Where(id => _conductNames.ContainsKey(id))
            .GroupBy(id => id)
            .Select(group => (Name: _conductNames[group.Key], Count: group.Count()))
            .OrderByDescending(x => x.Count).ThenBy(x => x.Name, StringComparer.CurrentCulture).ToList();
        var categories = period.Select(x =>
        {
            int? leadId = x.Sale.ArchivedClientId;
            if (!leadId.HasValue) return -1;
            if (!_leadCategories.TryGetValue(leadId.Value, out int? categoryId)) return 0;
            return categoryId.HasValue && _categoryNames.ContainsKey(categoryId.Value)
                ? categoryId.Value : 0;
        }).GroupBy(id => id)
            .Select(group => (Name: group.Key == -1 ? AppStrings.SalesInsightsAddedDirectly
                : group.Key == 0 ? AppStrings.SalesInsightsNoCategory : _categoryNames[group.Key],
                Count: group.Count()))
            .OrderByDescending(x => x.Count).ThenBy(x => x.Name, StringComparer.CurrentCulture).ToList();
        RenderChart(_conductChart, AppStrings.SalesInsightsConductIcon,
            AppStrings.ConductsHeading, conducts, total, _allConducts, ConductPalette,
            () => { _allConducts = !_allConducts; Render(); });
        RenderChart(_categoryChart, AppStrings.SalesInsightsLeadIcon,
            AppStrings.SalesInsightsLeadTypes, categories, total, _allCategories, LeadPalette,
            () => { _allCategories = !_allCategories; Render(); });
    }

    private static void RenderChart(VerticalStackLayout chart, string icon, string heading,
        IReadOnlyList<(string Name, int Count)> data, int total, bool showAll,
        IReadOnlyList<string> palette, Action toggle)
    {
        chart.Children.Clear();
        var title = new Grid { Style = GetStyle("SalesInsightTitleHeaderStyle"), ColumnSpacing = 5,
            ColumnDefinitions = { new ColumnDefinition(GridLength.Auto),
                new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) } };
        title.Add(new Label { Text = icon, Style = GetStyle("PointBreakdownNameStyle"),
            FontSize = 17, VerticalTextAlignment = TextAlignment.Center }, 0, 0);
        title.Add(new Label { Text = heading, Style = GetStyle("PointBreakdownNameStyle"),
            FontAttributes = FontAttributes.Bold, LineBreakMode = LineBreakMode.TailTruncation,
            VerticalTextAlignment = TextAlignment.Center }, 1, 0);
        title.Add(new Label { Text = AppStrings.SalesInsightsBasedOn(total),
            Style = GetStyle("PointBreakdownMutedStyle"),
            VerticalTextAlignment = TextAlignment.Center,
            HorizontalTextAlignment = TextAlignment.End }, 2, 0);
        chart.Children.Add(title);
        if (data.Count == 0)
        {
            chart.Children.Add(new Label { Text = AppStrings.SalesInsightsNoData,
                Style = GetStyle("PointBreakdownMutedStyle") });
            return;
        }
        int maximum = data[0].Count;
        int rows = showAll ? data.Count : Math.Min(8, data.Count);
        for (int index = 0; index < rows; index++)
        {
            var item = data[index];
            var header = new Grid { Style = GetStyle("SalesInsightRowHeaderStyle"), ColumnSpacing = 6,
                ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) } };
            header.Add(new Label { Text = item.Name, Style = GetStyle("PointBreakdownNameStyle") }, 0, 0);
            header.Add(new Label { Text = AppStrings.SalesInsightsRowValue(item.Count, total),
                Style = GetStyle("PointBreakdownMutedStyle"), VerticalTextAlignment = TextAlignment.Center }, 1, 0);
            var bar = new Grid { HeightRequest = 10, ColumnSpacing = 0,
                ColumnDefinitions = {
                    new ColumnDefinition(new GridLength(item.Count, GridUnitType.Star)),
                    new ColumnDefinition(new GridLength(maximum - item.Count, GridUnitType.Star)) } };
            var track = new Border { Style = GetStyle("SalesInsightTrackStyle") };
            bar.Add(track, 0, 0);
            Grid.SetColumnSpan(track, 2);
            bar.Add(new Border { Style = GetStyle("SalesInsightFillStyle"),
                BackgroundColor = Color(palette[Math.Min(index, palette.Count - 1)]) }, 0, 0);
            chart.Children.Add(new VerticalStackLayout { Spacing = 2, Children = { header, bar } });
        }
        if (data.Count > 8)
        {
            var button = new Button { Style = GetStyle("PointBreakdownToggleStyle"),
                Text = showAll ? AppStrings.SalesInsightsShowLess : AppStrings.SalesInsightsShowAll };
            button.Clicked += (_, _) => toggle();
            chart.Children.Add(button);
        }
    }
}
