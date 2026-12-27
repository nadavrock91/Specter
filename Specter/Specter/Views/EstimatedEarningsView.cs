using Specter.Models;
using Specter.Services;

namespace Specter.Views;

public sealed class EstimatedEarningsView : ContentView
{
    private readonly Func<SaleType, Task> _editType;
    private readonly Label _title = new() { Style = GetStyle("PointBreakdownNameStyle"),
        FontAttributes = FontAttributes.Bold };
    private readonly Label _earnedCaption = new() { Style = GetStyle("PointBreakdownMutedStyle") };
    private readonly Label _earnedValue = new() { Style = GetStyle("PointBreakdownValueStyle") };
    private readonly Label _pendingCaption = new() { Style = GetStyle("PointBreakdownMutedStyle") };
    private readonly Label _pendingValue = new() { Style = GetStyle("PointBreakdownValueStyle") };
    private readonly VerticalStackLayout _types = new() { Spacing = 6 };
    private IReadOnlyList<SaleRecord> _sales = [];
    private IReadOnlyList<SaleType> _saleTypes = [];
    private DateTime _month = new(DateTime.Today.Year, DateTime.Today.Month, 1);

    public EstimatedEarningsView(Func<SaleType, Task> editType)
    {
        _editType = editType;
        var totals = new Grid { ColumnSpacing = 10,
            BackgroundColor = Color("PointBreakdownPanel"),
            ColumnDefinitions = { new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Star) } };
        totals.Add(new VerticalStackLayout { Spacing = 2,
            Children = { _earnedCaption, _earnedValue } }, 0, 0);
        totals.Add(new VerticalStackLayout { Spacing = 2,
            Children = { _pendingCaption, _pendingValue } }, 1, 0);
        Content = new Frame { Style = GetStyle("PointBreakdownPanelStyle"),
            Content = new VerticalStackLayout { Spacing = 9,
                Children = { _title, totals, _types } } };
        Render();
    }

    public void SetData(DateTime month, IReadOnlyList<SaleRecord> sales,
        IReadOnlyList<SaleType> saleTypes)
    {
        _month = month;
        _sales = sales;
        _saleTypes = saleTypes;
        Render();
    }

    public void ApplyLocalizedStrings() => Render();

    private static Style GetStyle(string key) => (Style)Application.Current!.Resources[key];
    private static Color Color(string key) => (Color)Application.Current!.Resources[key];
    private static bool IsConnected(Sale sale) =>
        sale.StatusCode == SaleStatusValues.Connected && sale.ConnectedDate.HasValue;

    private void Render()
    {
        FlowDirection = AppLayout.CurrentFlowDirection;
        var pricedTypes = _saleTypes.Where(type => type.CommissionAmount.HasValue).ToList();
        IsVisible = pricedTypes.Count > 0;
        if (!IsVisible) return;

        DateTime end = _month.AddMonths(1);
        decimal earnedTotal = 0, pendingTotal = 0;
        _types.Children.Clear();
        _title.Text = AppStrings.EstimatedEarnings;
        _earnedCaption.Text = AppStrings.EstimatedEarnedMonth(_month);
        _pendingCaption.Text = AppStrings.EstimatedPendingAll;
        foreach (var type in pricedTypes)
        {
            int earnedCount = 0, pendingCount = 0;
            foreach (var record in _sales.Where(record => record.TypeIds.Contains(type.Id)))
            {
                var sale = record.Sale;
                bool connected = IsConnected(sale);
                if (type.PaymentBasis == SaleTypePaymentBasis.OnSale)
                {
                    if (sale.Date >= _month && sale.Date < end) earnedCount++;
                }
                else
                {
                    if (connected && sale.ConnectedDate >= _month && sale.ConnectedDate < end)
                        earnedCount++;
                    if (!connected) pendingCount++;
                }
            }
            decimal amount = type.CommissionAmount!.Value;
            decimal earned = amount * earnedCount;
            decimal pending = amount * pendingCount;
            earnedTotal += earned;
            pendingTotal += pending;
            var row = new Frame { Style = GetStyle("PointBreakdownCardStyle"),
                Content = new VerticalStackLayout { Spacing = 2, Children =
                {
                    new Label { Text = type.Name, Style = GetStyle("PointBreakdownNameStyle"),
                        FontAttributes = FontAttributes.Bold },
                    new Label { Text = AppStrings.EstimatedTypeBreakdown(
                        earnedCount, earned, pendingCount, pending),
                        Style = GetStyle("PointBreakdownMutedStyle") },
                    new Label { Text = AppStrings.SaleTypeCommissionEdit,
                        Style = GetStyle("PointBreakdownMutedStyle") }
                } } };
            var tap = new TapGestureRecognizer();
            tap.Tapped += async (_, _) => await _editType(type);
            row.GestureRecognizers.Add(tap);
            _types.Children.Add(row);
        }
        _earnedValue.Text = AppStrings.SaleTypeMoney(earnedTotal);
        _pendingValue.Text = AppStrings.SaleTypeMoney(pendingTotal);
    }
}
