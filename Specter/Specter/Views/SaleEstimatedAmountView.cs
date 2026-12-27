using Specter.Services;

namespace Specter.Views;

public sealed class SaleEstimatedAmountView : VerticalStackLayout
{
    private readonly Label _amount = new()
    {
        Style = (Style)Application.Current!.Resources["PointBreakdownNameStyle"],
        FontAttributes = FontAttributes.Bold
    };
    private readonly Label _state = new()
    {
        Style = (Style)Application.Current!.Resources["PointBreakdownMutedStyle"]
    };
    private SaleEstimatedSummary _summary;

    public SaleEstimatedAmountView()
    {
        Style = (Style)Application.Current!.Resources["SaleEstimatedAmountStyle"];
        Spacing = 0;
        IsVisible = false;
        Children.Add(_amount);
        Children.Add(_state);
    }

    public void SetData(SaleEstimatedSummary summary)
    {
        _summary = summary;
        ApplyLocalizedStrings();
    }

    public void ApplyLocalizedStrings()
    {
        IsVisible = _summary.HasAmount;
        if (!IsVisible) return;
        FlowDirection = AppLayout.CurrentFlowDirection;
        _amount.Text = AppStrings.SaleTypeMoney(_summary.Total);
        _state.Text = AppStrings.SaleEstimatedState(_summary.Earned, _summary.Pending,
            _summary.HasEarned, _summary.HasPending);
    }
}
