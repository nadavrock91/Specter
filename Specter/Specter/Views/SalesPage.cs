using Specter.Models;
using Specter.Services;

namespace Specter.Views;

public sealed class SalesPage : LocalizedContentPage
{
    private readonly ClientDatabaseService _db;
    private readonly SalesService _sales;
    private readonly string _username;
    private readonly Label _count = new() { TextColor = Colors.White, FontSize = 52,
        FontAttributes = FontAttributes.Bold };
    private readonly Label _countCaption = new() { TextColor = Colors.White, FontSize = 15 };
    private readonly Label _monthLabel = new() { TextColor = Colors.White, FontSize = 20,
        VerticalTextAlignment = TextAlignment.Center };
    private readonly Button _previous = Button("#424242");
    private readonly Button _next = Button("#424242");
    private readonly Button _today = Button("#424242");
    private readonly Button _connectedTab = Button("#1565C0");
    private readonly Button _pendingTab = Button("#424242");
    private readonly Button _add = Button("#1565C0");
    private readonly HorizontalStackLayout _typeTabs = new() { Spacing = 6 };
    private readonly ScrollView _typeTabScroll;
    private readonly VerticalStackLayout _rows = new() { Spacing = 6 };
    private readonly Label _breakdownHeading = new() { TextColor = Colors.White, FontSize = 14 };
    private readonly Label _breakdown = new() { TextColor = Colors.White, FontSize = 12 };
    private DateTime _month = new(DateTime.Today.Year, DateTime.Today.Month, 1);
    private bool _pending;
    private int _selectedTypeId;
    private bool _loaded;

    public SalesPage(ClientDatabaseService db, string username)
    {
        _db = db;
        _sales = new SalesService(db);
        _username = username;
        _typeTabScroll = new ScrollView
        {
            Orientation = ScrollOrientation.Horizontal,
            HeightRequest = 44,
            Content = _typeTabs
        };
        BackgroundColor = Color.FromArgb("#1A1A2E");
        _previous.Clicked += async (_, _) => { _month = _month.AddMonths(-1); await ReloadAsync(); };
        _next.Clicked += async (_, _) => { _month = _month.AddMonths(1); await ReloadAsync(); };
        _today.Clicked += async (_, _) =>
        {
            _month = new(DateTime.Today.Year, DateTime.Today.Month, 1);
            await ReloadAsync();
        };
        _connectedTab.Clicked += async (_, _) => { _pending = false; await ReloadAsync(); };
        _pendingTab.Clicked += async (_, _) => { _pending = true; await ReloadAsync(); };
        _add.Clicked += async (_, _) =>
            await DiagnosticNavigation.PushAsync(Navigation, new AddSalePage(_db, _username,
                initialTypeId: _selectedTypeId > 0 ? _selectedTypeId : null));
        _connectedTab.FontSize = 12;
        _pendingTab.FontSize = 12;
        var tabs = new Grid { ColumnSpacing = 6, ColumnDefinitions =
        {
            new ColumnDefinition(GridLength.Star),
            new ColumnDefinition(new GridLength(2, GridUnitType.Star))
        } };
        tabs.Add(_connectedTab, 0, 0);
        tabs.Add(_pendingTab, 1, 0);
        Content = new ScrollView { Content = new VerticalStackLayout
        {
            Padding = new Thickness(16), Spacing = 10,
            Children =
            {
                new HorizontalStackLayout { Spacing = 14, Children =
                {
                    new VerticalStackLayout { Spacing = 0, Children = { _count, _countCaption } },
                    new VerticalStackLayout { Spacing = 4, Children =
                    {
                        new HorizontalStackLayout { Spacing = 6, Children = { _previous, _monthLabel, _next } },
                        _today
                    } }
                } },
                tabs,
                _add, _typeTabScroll, _rows, _breakdownHeading, _breakdown
            }
        } };
        ApplyLocalizedStrings();
    }

    private static Button Button(string color) => new()
    {
        BackgroundColor = Color.FromArgb(color), TextColor = Colors.White,
        Padding = new Thickness(8, 5)
    };

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (!await WaitForAppearingNavigationAsync()) return;
        var notice = await _sales.TakeMigrationNoticeAsync();
        if (notice != null)
            await DisplayAlert(AppStrings.SalesTitle,
                AppStrings.SaleMigrationResult(notice.ConductCount, notice.LinkedArchiveCount), AppStrings.Ok);
        await ReloadAsync();
        _loaded = true;
    }

    internal override async Task RefreshAfterSyncAsync()
    {
        await base.RefreshAfterSyncAsync();
        await ReloadAsync();
    }

    private async Task ReloadAsync()
    {
        var all = await _sales.GetMonthAsync(_username, null);
        var connected = all.Where(x => x.Sale.StatusCode == SaleStatusValues.Connected &&
            x.Sale.ConnectedDate.HasValue && x.Sale.ConnectedDate.Value.Year == _month.Year &&
            x.Sale.ConnectedDate.Value.Month == _month.Month)
            .OrderByDescending(x => x.Sale.ConnectedDate).ThenByDescending(x => x.Sale.Id).ToList();
        var pending = all.Where(x => x.Sale.StatusCode != SaleStatusValues.Connected ||
            !x.Sale.ConnectedDate.HasValue)
            .OrderBy(x => x.Sale.Date).ThenBy(x => x.Sale.Id).ToList();
        var saleTypes = await _sales.GetTypesAsync(_username);
        bool hasNoType = all.Any(x => x.TypeIds.Count == 0);
        if ((_selectedTypeId > 0 && saleTypes.All(x => x.Id != _selectedTypeId)) ||
            (_selectedTypeId == -1 && !hasNoType)) _selectedTypeId = 0;
        var currentView = _pending ? pending : connected;
        _typeTabs.Children.Clear();
        AddTypeTab(0, AppStrings.SaleTypeTab(AppStrings.AllLeadTypes, currentView.Count));
        foreach (var type in saleTypes)
            AddTypeTab(type.Id, AppStrings.SaleTypeTab(type.Name,
                currentView.Count(x => x.TypeIds.Contains(type.Id))));
        if (hasNoType)
            AddTypeTab(-1, AppStrings.SaleTypeTab(AppStrings.NoSaleType,
                currentView.Count(x => x.TypeIds.Count == 0)));
        var addType = Button("#424242");
        addType.Text = AppStrings.SaleTypeAddTab;
        addType.Clicked += async (_, _) =>
        {
            var type = await SaleTypeFlow.CreateAsync(this, _sales, _username);
            if (type == null) return;
            _selectedTypeId = type.Id;
            await ReloadAsync();
        };
        _typeTabs.Children.Add(addType);
        _count.Text = AppLayout.FixedText(connected.Count);
        _monthLabel.Text = AppLayout.FixedText(_month.ToString("MM/yyyy"));
        _pendingTab.Text = AppStrings.NotConnectedYetCount(pending.Count);
        _connectedTab.BackgroundColor = Color.FromArgb(_pending ? "#424242" : "#1565C0");
        _pendingTab.BackgroundColor = Color.FromArgb(_pending ? "#1565C0" : "#424242");
        _rows.Children.Clear();
        var shown = _selectedTypeId switch
        {
            0 => currentView,
            -1 => currentView.Where(x => x.TypeIds.Count == 0).ToList(),
            _ => currentView.Where(x => x.TypeIds.Contains(_selectedTypeId)).ToList()
        };
        foreach (var record in shown)
        {
            var sale = record.Sale;
            string rowText = string.IsNullOrWhiteSpace(sale.Name)
                ? sale.ClientNumber : sale.Name + "  " + sale.ClientNumber;
            var open = Button("#2A2A3E");
            open.Text = rowText;
            open.FontSize = 14;
            open.HorizontalOptions = LayoutOptions.FillAndExpand;
            open.LineBreakMode = LineBreakMode.TailTruncation;
            open.Clicked += async (_, _) =>
                await DiagnosticNavigation.PushAsync(Navigation,
                    new SaleDetailPage(_db, _username, sale.Id));
            var row = new HorizontalStackLayout { Spacing = 4, Children = { open } };
            if (_pending)
            {
                var mark = Button("#2E7D32");
                mark.Text = AppStrings.ConnectedQuick;
                mark.FontSize = 11;
                mark.Clicked += async (_, _) =>
                {
                    await _sales.SetConnectedAsync(_username, sale.Id, DateTime.Today);
                    _month = new(DateTime.Today.Year, DateTime.Today.Month, 1);
                    _pending = false;
                    await ReloadAsync();
                };
                row.Children.Add(mark);
            }
            _rows.Children.Add(row);
        }
        _breakdownHeading.IsVisible = !_pending;
        _breakdown.IsVisible = !_pending;
        if (!_pending)
        {
            var types = saleTypes.ToDictionary(x => x.Id, x => x.Name);
            var conducts = (await _sales.GetConductsAsync(_username)).ToDictionary(x => x.Id, x => x.Name);
            var typeCounts = connected.SelectMany(x => x.TypeIds).GroupBy(x => x)
                .Where(x => types.ContainsKey(x.Key)).Select(x => types[x.Key] + ": " + x.Count());
            var conductCounts = connected.SelectMany(x => x.ConductIds).GroupBy(x => x)
                .Where(x => conducts.ContainsKey(x.Key)).Select(x => conducts[x.Key] + ": " + x.Count());
            _breakdown.Text = AppStrings.SaleTypesHeading + ": " + string.Join(", ", typeCounts) +
                Environment.NewLine + AppStrings.ConductsHeading + ": " + string.Join(", ", conductCounts);
        }
    }

    private void AddTypeTab(int id, string text)
    {
        var tab = Button(id == _selectedTypeId ? "#1565C0" : "#424242");
        tab.Text = text;
        tab.FontSize = 12;
        tab.Clicked += async (_, _) => { _selectedTypeId = id; await ReloadAsync(); };
        _typeTabs.Children.Add(tab);
    }

    protected override void ApplyLocalizedStrings()
    {
        Title = AppStrings.SalesTitle;
        _countCaption.Text = AppStrings.ConnectedSales;
        _previous.Text = AppStrings.PreviousMonth;
        _next.Text = AppStrings.NextMonth;
        _today.Text = AppStrings.CurrentMonth;
        _connectedTab.Text = AppStrings.Connected;
        _add.Text = AppStrings.AddSale;
        _breakdownHeading.Text = AppStrings.MonthBreakdown;
        if (_loaded) _ = ReloadAsync();
    }
}
