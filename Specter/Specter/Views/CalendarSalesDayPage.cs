using System.Globalization;
using Specter.Services;

namespace Specter.Views;

public sealed class CalendarSalesDayPage : LocalizedContentPage
{
    private readonly SalesService _sales;
    private readonly ClientDatabaseService _database;
    private readonly string _username;
    private readonly DateTime? _date;
    private readonly VerticalStackLayout _rows = new() { Spacing = 8 };
    private readonly Label _empty = new()
    {
        Style = (Style)Application.Current!.Resources["PointBreakdownMutedStyle"]
    };
    private IReadOnlyList<SaleRecord> _records = [];
    private IReadOnlyDictionary<int, string> _typeNames = new Dictionary<int, string>();
    private bool _loaded;
    private bool _busy;

    public CalendarSalesDayPage(ClientDatabaseService database, string username, DateTime? date)
    {
        _database = database;
        _sales = new SalesService(database);
        _username = username;
        _date = date?.Date;
        Style = (Style)Application.Current!.Resources["SaleBatchPageStyle"];
        Content = new ScrollView
        {
            Content = new VerticalStackLayout
            {
                Padding = new Thickness(16), Spacing = 8,
                Children = { _empty, _rows }
            }
        };
        ApplyLocalizedStrings();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (!await WaitForAppearingNavigationAsync()) return;
        await ReloadAsync();
    }

    internal override async Task RefreshAfterSyncAsync()
    {
        await base.RefreshAfterSyncAsync();
        await ReloadAsync();
    }

    private async Task ReloadAsync()
    {
        _records = _date.HasValue
            ? await _sales.GetCalendarSalesAsync(_username, _date.Value, _date.Value)
            : await _sales.GetCalendarSalesWithoutDateAsync(_username);
        _typeNames = (await _sales.GetTypesAsync(_username))
            .ToDictionary(type => type.Id, type => type.Name);
        _loaded = true;
        RenderRows();
    }

    private void RenderRows()
    {
        _rows.Children.Clear();
        _empty.IsVisible = _records.Count == 0;
        foreach (var record in _records)
        {
            var sale = record.Sale;
            var open = new Button
            {
                Style = (Style)Application.Current!.Resources["SaleEntryButtonStyle"],
                Text = AppStrings.CalendarSaleChip(sale.Name,
                    record.TypeIds.Where(_typeNames.ContainsKey).Select(id => _typeNames[id]))
            };
            open.Clicked += async (_, _) => await DiagnosticNavigation.PushAsync(Navigation,
                new SaleDetailPage(_database, _username, sale.Id));
            var mark = new Button
            {
                Style = (Style)Application.Current.Resources["SaleEntryButtonStyle"],
                Text = AppStrings.MarkConnected
            };
            mark.Clicked += async (_, _) =>
            {
                if (_busy) return;
                _busy = true;
                try { await _sales.SetConnectedAsync(_username, sale.Id, DateTime.Today); await ReloadAsync(); }
                finally { _busy = false; }
            };
            var change = new Button
            {
                Style = (Style)Application.Current.Resources["SaleEntryButtonStyle"],
                Text = AppStrings.SaleChangeFollowUpDate
            };
            change.Clicked += async (_, _) => await DiagnosticNavigation.PushAsync(Navigation,
                new SaleDetailPage(_database, _username, sale.Id));
            _rows.Children.Add(new Frame
            {
                Style = (Style)Application.Current.Resources["PointBreakdownCardStyle"],
                Content = new VerticalStackLayout
                {
                    Spacing = 6, Children =
                    {
                        open,
                        new Label
                        {
                            Style = (Style)Application.Current.Resources["PointBreakdownMutedStyle"],
                            Text = sale.FollowUpDate.HasValue
                                ? sale.FollowUpDate.Value.ToString("g")
                                : AppStrings.SaleNoFollowUpDate
                        },
                        new FlexLayout
                        {
                            Direction = Microsoft.Maui.Layouts.FlexDirection.Row,
                            Wrap = Microsoft.Maui.Layouts.FlexWrap.Wrap,
                            Children = { mark, change }
                        }
                    }
                }
            });
        }
    }

    protected override void ApplyLocalizedStrings()
    {
        Title = _date.HasValue
            ? AppLayout.FixedText(_date.Value.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture))
            : AppStrings.CalendarNoDateSalesTitle;
        _empty.Text = AppStrings.NoSalesOnCalendarDay;
        if (_loaded) RenderRows();
    }
}
