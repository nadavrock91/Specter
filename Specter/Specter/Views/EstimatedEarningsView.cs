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
    private void Render()
    {
        FlowDirection = AppLayout.CurrentFlowDirection;
        var summary = SaleEstimatedAmounts.ForMonth(_month, _sales, _saleTypes);
        IsVisible = summary.Types.Count > 0;
        if (!IsVisible) return;

        _types.Children.Clear();
        _title.Text = AppStrings.EstimatedEarnings;
        _earnedCaption.Text = AppStrings.EstimatedEarnedMonth(_month);
        _pendingCaption.Text = AppStrings.EstimatedPendingAll;
        foreach (var total in summary.Types)
        {
            var type = total.Type;
            var row = new Frame { Style = GetStyle("PointBreakdownCardStyle"),
                Content = new VerticalStackLayout { Spacing = 2, Children =
                {
                    new Label { Text = type.Name, Style = GetStyle("PointBreakdownNameStyle"),
                        FontAttributes = FontAttributes.Bold },
                    new Label { Text = AppStrings.EstimatedTypeBreakdown(
                        total.EarnedCount, total.Earned, total.PendingCount, total.Pending),
                        Style = GetStyle("PointBreakdownMutedStyle") },
                    new Label { Text = AppStrings.SaleTypeCommissionEdit,
                        Style = GetStyle("PointBreakdownMutedStyle") }
                } } };
            var tap = new TapGestureRecognizer();
            tap.Tapped += async (_, _) => await _editType(type);
            row.GestureRecognizers.Add(tap);
            _types.Children.Add(row);
        }
        _earnedValue.Text = AppStrings.SaleTypeMoney(summary.Earned);
        _pendingValue.Text = AppStrings.SaleTypeMoney(summary.Pending);
    }
}
