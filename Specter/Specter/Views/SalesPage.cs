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
    private readonly Entry _search = new();
    private readonly Button _clearSearch = new();
    private readonly Button _connectedTab = Button("#1565C0");
    private readonly Button _pendingTab = Button("#424242");
    private readonly Button _add = Button("#1565C0");
    private readonly Button _addSeveral = new()
    {
        Style = (Style)Application.Current!.Resources["SaleEntryButtonStyle"]
    };
    private readonly Label _batchAddedHeading = new()
    {
        Style = (Style)Application.Current!.Resources["PointBreakdownNameStyle"],
        FontAttributes = FontAttributes.Bold
    };
    private readonly VerticalStackLayout _batchAddedRows = new() { Spacing = 6 };
    private readonly Frame _batchAddedPanel;
    private IReadOnlyList<int> _batchAddedIds = [];
    private readonly HorizontalStackLayout _typeTabs = new() { Spacing = 6 };
    private readonly ScrollView _typeTabScroll;
    private readonly VerticalStackLayout _rows = new() { Spacing = 6 };
    private readonly Label _breakdownHeading = new() { TextColor = Colors.White, FontSize = 14 };
    private readonly Label _breakdown = new() { TextColor = Colors.White, FontSize = 12 };
    private readonly SalesInsightsView _insights;
    private readonly EstimatedEarningsView _earnings;
    private readonly Button _amountsButton = new()
    {
        Style = (Style)Application.Current!.Resources["PointBreakdownToggleStyle"]
    };
    private readonly VerticalStackLayout _amountsRows = new() { Spacing = 6 };
    private readonly Frame _amountsPanel;
    private IReadOnlyList<SaleType> _saleTypes = [];
    private bool _amountsExpanded;
    private DateTime _month = new(DateTime.Today.Year, DateTime.Today.Month, 1);
    private bool _pending;
    private int _selectedTypeId;
    private bool _loaded;
    private int _reloadVersion;

    public SalesPage(ClientDatabaseService db, string username)
    {
        _db = db;
        _sales = new SalesService(db);
        _username = username;
        _insights = new SalesInsightsView(username);
        _earnings = new EstimatedEarningsView(EditTypeAmountAsync);
        _batchAddedPanel = new Frame
        {
            Style = (Style)Application.Current!.Resources["PointBreakdownPanelStyle"],
            Content = new VerticalStackLayout { Spacing = 8,
                Children = { _batchAddedHeading, _batchAddedRows } },
            IsVisible = false
        };
        _amountsPanel = new Frame
        {
            Style = (Style)Application.Current!.Resources["PointBreakdownPanelStyle"],
            Content = _amountsRows,
            IsVisible = false
        };
        _amountsButton.Clicked += (_, _) =>
        {
            _amountsExpanded = !_amountsExpanded;
            _amountsPanel.IsVisible = _amountsExpanded;
            if (_amountsExpanded) RenderAmountRows();
        };
        _typeTabScroll = new ScrollView
        {
            Orientation = ScrollOrientation.Horizontal,
            HeightRequest = 44,
            Content = _typeTabs
        };
        _search.Style = (Style)Application.Current!.Resources["DarkSearchEntryStyle"];
        _search.HorizontalOptions = LayoutOptions.Fill;
        _search.TextChanged += async (_, _) =>
        {
            _clearSearch.IsVisible = !string.IsNullOrEmpty(_search.Text);
            await ReloadAsync();
        };
        _clearSearch.Style = (Style)Application.Current.Resources["DarkSearchClearStyle"];
        _clearSearch.IsVisible = false;
        _clearSearch.Clicked += (_, _) => _search.Text = string.Empty;
        var searchRow = new Grid { ColumnDefinitions =
        {
            new ColumnDefinition(GridLength.Star),
            new ColumnDefinition(GridLength.Auto)
        } };
        searchRow.Add(_search, 0, 0);
        searchRow.Add(_clearSearch, 1, 0);
        var searchFrame = new Frame
        {
            Style = (Style)Application.Current.Resources["DarkSearchFrameStyle"],
            Content = searchRow
        };
        BackgroundColor = Color.FromArgb("#1A1A2E");
        _previous.Clicked += async (_, _) => { _batchAddedIds = []; _month = _month.AddMonths(-1); await ReloadAsync(); };
        _next.Clicked += async (_, _) => { _batchAddedIds = []; _month = _month.AddMonths(1); await ReloadAsync(); };
        _today.Clicked += async (_, _) =>
        {
            _batchAddedIds = [];
            _month = new(DateTime.Today.Year, DateTime.Today.Month, 1);
            await ReloadAsync();
        };
        _connectedTab.Clicked += async (_, _) => { _pending = false; await ReloadAsync(); };
        _pendingTab.Clicked += async (_, _) => { _pending = true; await ReloadAsync(); };
        _add.Clicked += async (_, _) =>
            await DiagnosticNavigation.PushAsync(Navigation, new AddSalePage(_db, _username,
                initialTypeId: _selectedTypeId > 0 ? _selectedTypeId : null));
        _addSeveral.Clicked += async (_, _) =>
        {
            var page = new BatchAddSalesPage(_db, _username);
            await DiagnosticNavigation.PushAsync(Navigation, page);
            var result = await page.WaitForResultAsync();
            if (!result.HasValue) return;
            _month = result.Value.Month;
            _batchAddedIds = result.Value.SaleIds;
            _selectedTypeId = 0;
            _pending = !result.Value.FirstConnected;
            _search.Text = string.Empty;
            await ReloadAsync();
        };
        _connectedTab.FontSize = 12;
        _pendingTab.FontSize = 12;
        var tabs = new Grid { ColumnSpacing = 6, ColumnDefinitions =
        {
            new ColumnDefinition(GridLength.Star),
            new ColumnDefinition(new GridLength(2, GridUnitType.Star))
        } };
        tabs.Add(_connectedTab, 0, 0);
        tabs.Add(_pendingTab, 1, 0);
        var addRow = new Grid { ColumnSpacing = 8, ColumnDefinitions =
        {
            new ColumnDefinition(GridLength.Star),
            new ColumnDefinition(GridLength.Star)
        } };
        addRow.Add(_add, 0, 0);
        addRow.Add(_addSeveral, 1, 0);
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
                _amountsButton, _amountsPanel, _earnings, _insights, searchFrame, tabs,
                addRow, _batchAddedPanel,
                _typeTabScroll, _rows, _breakdownHeading, _breakdown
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
        int version = ++_reloadVersion;
        string query = _search.Text?.Trim() ?? "";
        bool searching = query.Length > 0;
        var all = await _sales.GetMonthAsync(_username, null);
        var saleTypes = await _sales.GetTypesAsync(_username);
        var saleConducts = await _sales.GetConductsAsync(_username);
        var categories = await _db.GetCategoriesAsync(_username);
        var leadCategories = await _sales.GetLinkedLeadCategoryIdsAsync(_username,
            all.Where(x => x.Sale.ArchivedClientId.HasValue)
                .Select(x => x.Sale.ArchivedClientId!.Value).Distinct().ToArray());
        if (version != _reloadVersion) return;
        var typeNames = saleTypes.ToDictionary(x => x.Id, x => x.Name);
        var typeMap = saleTypes.ToDictionary(x => x.Id);
        var conductNames = saleConducts.ToDictionary(x => x.Id, x => x.Name);
        _saleTypes = saleTypes;
        RenderBatchAdded(all, typeNames);
        if (_amountsExpanded) RenderAmountRows();
        _earnings.SetData(_month, all, saleTypes);
        _insights.SetData(_month, all, conductNames,
            categories.ToDictionary(x => x.Id, x => x.Name), leadCategories);
        var matched = searching
            ? all.Where(x => MatchesSearch(x, query, typeNames, conductNames)).ToList()
            : all;
        var monthlyConnected = all.Where(x => IsConnected(x.Sale) &&
            x.Sale.ConnectedDate!.Value.Year == _month.Year &&
            x.Sale.ConnectedDate.Value.Month == _month.Month)
            .OrderByDescending(x => x.Sale.ConnectedDate).ThenByDescending(x => x.Sale.Id).ToList();
        var connected = (searching ? matched : monthlyConnected).Where(x => IsConnected(x.Sale))
            .OrderByDescending(x => x.Sale.ConnectedDate).ThenByDescending(x => x.Sale.Id).ToList();
        var pending = matched.Where(x => !IsConnected(x.Sale))
            .OrderBy(x => x.Sale.Date).ThenBy(x => x.Sale.Id).ToList();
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
        _count.Text = AppLayout.FixedText(monthlyConnected.Count);
        _monthLabel.Text = searching ? AppStrings.SalesAllMonths
            : AppLayout.FixedText(_month.ToString("MM/yyyy"));
        _previous.IsEnabled = !searching;
        _next.IsEnabled = !searching;
        _today.IsEnabled = !searching;
        _connectedTab.Text = searching
            ? AppStrings.ConnectedSalesTabCount(connected.Count) : AppStrings.Connected;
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
            if (searching)
                rowText += Environment.NewLine + AppStrings.SaleSearchDates(
                    sale.Date, _pending ? null : sale.ConnectedDate);
            var open = Button("#2A2A3E");
            open.Text = rowText;
            open.FontSize = searching ? 12 : 14;
            open.HorizontalOptions = LayoutOptions.FillAndExpand;
            open.LineBreakMode = searching ? LineBreakMode.WordWrap : LineBreakMode.TailTruncation;
            if (searching) open.MinimumHeightRequest = 58;
            open.Clicked += async (_, _) =>
                await DiagnosticNavigation.PushAsync(Navigation,
                    new SaleDetailPage(_db, _username, sale.Id));
            var amount = new SaleEstimatedAmountView();
            amount.SetData(SaleEstimatedAmounts.Summarize(record, typeMap));
            var amountTap = new TapGestureRecognizer();
            amountTap.Tapped += async (_, _) =>
                await DiagnosticNavigation.PushAsync(Navigation,
                    new SaleDetailPage(_db, _username, sale.Id));
            amount.GestureRecognizers.Add(amountTap);
            var row = new Grid
            {
                Style = (Style)Application.Current!.Resources["SaleEstimatedRowStyle"],
                ColumnDefinitions =
                {
                    new ColumnDefinition(GridLength.Star),
                    new ColumnDefinition(GridLength.Auto),
                    new ColumnDefinition(GridLength.Auto)
                }
            };
            row.Add(open, 0, 0);
            row.Add(amount, 1, 0);
            if (_pending)
            {
                var mark = Button("#2E7D32");
                mark.Text = AppStrings.ConnectedQuick;
                mark.FontSize = 11;
                mark.Clicked += async (_, _) =>
                {
                    await _sales.SetConnectedAsync(_username, sale.Id, DateTime.Today);
                    if (!searching)
                        _month = new(DateTime.Today.Year, DateTime.Today.Month, 1);
                    _pending = false;
                    await ReloadAsync();
                };
                row.Add(mark, 2, 0);
            }
            _rows.Children.Add(row);
        }
        _breakdownHeading.IsVisible = !_pending && !searching;
        _breakdown.IsVisible = !_pending && !searching;
        if (!_pending && !searching)
        {
            var typeCounts = monthlyConnected.SelectMany(x => x.TypeIds).GroupBy(x => x)
                .Where(x => typeNames.ContainsKey(x.Key)).Select(x => typeNames[x.Key] + ": " + x.Count());
            _breakdown.Text = AppStrings.SaleTypesHeading + ": " + string.Join(", ", typeCounts);
        }
    }

    private static bool IsConnected(Sale sale) =>
        sale.StatusCode == SaleStatusValues.Connected && sale.ConnectedDate.HasValue;

    private void RenderBatchAdded(IReadOnlyList<SaleRecord> all,
        IReadOnlyDictionary<int, string> typeNames)
    {
        _batchAddedRows.Children.Clear();
        var ids = _batchAddedIds.ToHashSet();
        var records = all.Where(record => ids.Contains(record.Sale.Id)).ToList();
        _batchAddedPanel.IsVisible = records.Count > 0;
        foreach (var record in records)
        {
            var sale = record.Sale;
            var button = new Button
            {
                Style = (Style)Application.Current!.Resources["SaleEntryButtonStyle"],
                Text = AppStrings.BatchSalesConfirmationRow(sale.Date,
                    AppStrings.BatchSalesNameAndNumber(sale.Name, sale.ClientNumber),
                    AppStrings.BatchSalesTypeNames(record.TypeIds.Where(typeNames.ContainsKey)
                        .Select(id => typeNames[id])), IsConnected(sale)),
                LineBreakMode = LineBreakMode.WordWrap
            };
            button.Clicked += async (_, _) =>
                await DiagnosticNavigation.PushAsync(Navigation,
                    new SaleDetailPage(_db, _username, sale.Id));
            _batchAddedRows.Children.Add(button);
        }
    }

    private async Task EditTypeAmountAsync(SaleType type)
    {
        if (await SaleTypeFlow.EditCommissionAsync(this, _sales, type))
            await ReloadAsync();
    }

    private void RenderAmountRows()
    {
        _amountsRows.Children.Clear();
        if (_saleTypes.Count == 0)
        {
            _amountsRows.Children.Add(new Label { Text = AppStrings.SaleTypeAmountsEmpty,
                Style = (Style)Application.Current!.Resources["PointBreakdownMutedStyle"] });
            return;
        }
        foreach (var type in _saleTypes)
        {
            var row = new Frame
            {
                Style = (Style)Application.Current!.Resources["PointBreakdownCardStyle"],
                Content = new VerticalStackLayout { Spacing = 2, Children =
                {
                    new Label { Text = type.Name,
                        Style = (Style)Application.Current.Resources["PointBreakdownNameStyle"],
                        FontAttributes = FontAttributes.Bold },
                    new Label { Text = AppStrings.SaleTypeCommissionSummary(
                        type.CommissionAmount, type.PaymentBasis),
                        Style = (Style)Application.Current.Resources["PointBreakdownMutedStyle"] },
                    new Label { Text = AppStrings.SaleTypeCommissionEdit,
                        Style = (Style)Application.Current.Resources["PointBreakdownMutedStyle"] }
                } }
            };
            var tap = new TapGestureRecognizer();
            tap.Tapped += async (_, _) => await EditTypeAmountAsync(type);
            row.GestureRecognizers.Add(tap);
            _amountsRows.Children.Add(row);
        }
    }

    private static bool MatchesSearch(SaleRecord record, string query,
        IReadOnlyDictionary<int, string> typeNames, IReadOnlyDictionary<int, string> conductNames) =>
        record.Sale.Name.Contains(query, StringComparison.OrdinalIgnoreCase) ||
        record.Sale.ClientNumber.Contains(query, StringComparison.OrdinalIgnoreCase) ||
        record.TypeIds.Any(id => typeNames.TryGetValue(id, out var name) &&
            name.Contains(query, StringComparison.OrdinalIgnoreCase)) ||
        record.ConductIds.Any(id => conductNames.TryGetValue(id, out var name) &&
            name.Contains(query, StringComparison.OrdinalIgnoreCase));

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
        _addSeveral.Text = AppStrings.AddSeveralSales;
        _batchAddedHeading.Text = AppStrings.BatchSalesJustAdded;
        _search.Placeholder = AppStrings.SalesSearchPlaceholder;
        _clearSearch.Text = AppStrings.SalesSearchClearGlyph;
        SemanticProperties.SetDescription(_clearSearch, AppStrings.SalesSearchClear);
        _breakdownHeading.Text = AppStrings.MonthBreakdown;
        _insights.ApplyLocalizedStrings();
        _earnings.ApplyLocalizedStrings();
        _amountsButton.Text = AppStrings.SaleTypeAmountsTitle;
        if (_amountsExpanded) RenderAmountRows();
        if (_loaded) _ = ReloadAsync();
    }
}
