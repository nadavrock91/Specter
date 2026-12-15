using Microsoft.Maui.Graphics;
using Specter.Services;

namespace Specter.Views;

public sealed class PointsChart : ContentView
{
    private readonly GraphicsView _graphicsView;
    private readonly PointsChartDrawable _drawable = new();

    public PointsChart(double height)
    {
        _graphicsView = new GraphicsView
        {
            Drawable = _drawable,
            HeightRequest = height,
            HorizontalOptions = LayoutOptions.Fill
        };
        Content = _graphicsView;
    }

    public void SetData(
        IReadOnlyList<DailyPointTotal> totals,
        bool monthly,
        DateTime highlightedPeriod)
    {
        _drawable.SetData(totals, monthly, highlightedPeriod);
        _graphicsView.Invalidate();
    }

    private sealed class PointsChartDrawable : IDrawable
    {
        private IReadOnlyList<DailyPointTotal> _totals = [];
        private bool _monthly;
        private DateTime _highlightedPeriod;

        public void SetData(
            IReadOnlyList<DailyPointTotal> totals,
            bool monthly,
            DateTime highlightedPeriod)
        {
            _totals = totals;
            _monthly = monthly;
            _highlightedPeriod = highlightedPeriod.Date;
        }

        public void Draw(ICanvas canvas, RectF dirtyRect)
        {
            if (_totals.Count == 0 || dirtyRect.Width <= 0 || dirtyRect.Height <= 0)
                return;

            const float left = 8;
            const float right = 8;
            const float top = 14;
            const float bottom = 28;
            float chartWidth = Math.Max(1, dirtyRect.Width - left - right);
            float chartHeight = Math.Max(1, dirtyRect.Height - top - bottom);
            int maximum = Math.Max(1, _totals.Max(item => Math.Abs(item.Points)));
            float slotWidth = chartWidth / _totals.Count;
            float barWidth = Math.Max(2, Math.Min(24, slotWidth * 0.68f));
            float baseline = top + chartHeight / 2;
            bool hasNegative = _totals.Any(item => item.Points < 0);
            if (!hasNegative)
                baseline = top + chartHeight;

            canvas.StrokeColor = Color.FromArgb("#555568");
            canvas.StrokeSize = 1;
            canvas.DrawLine(left, baseline, left + chartWidth, baseline);

            int labelStep = _totals.Count <= 12
                ? 1
                : Math.Max(1, (int)Math.Ceiling(_totals.Count / 6d));
            for (int index = 0; index < _totals.Count; index++)
            {
                var item = _totals[index];
                float center = left + (index + 0.5f) * slotWidth;
                float availableHeight = hasNegative ? chartHeight / 2 : chartHeight;
                float height = Math.Abs(item.Points) / (float)maximum * availableHeight;
                float y = item.Points >= 0 ? baseline - height : baseline;
                bool highlighted = _monthly
                    ? item.Date.Year == _highlightedPeriod.Year &&
                      item.Date.Month == _highlightedPeriod.Month
                    : item.Date.Date == _highlightedPeriod.Date;
                canvas.FillColor = highlighted
                    ? Color.FromArgb("#FFD54F")
                    : Color.FromArgb("#42A5F5");
                canvas.FillRectangle(center - barWidth / 2, y, barWidth, Math.Max(1, height));

                if (index % labelStep != 0 && index != _totals.Count - 1)
                    continue;
                string label = _monthly
                    ? item.Date.ToString("MM/yy")
                    : item.Date.ToString("dd/MM");
                canvas.FontColor = Color.FromArgb("#BDBDBD");
                canvas.FontSize = 9;
                canvas.DrawString(
                    label,
                    center - Math.Max(22, slotWidth / 2),
                    dirtyRect.Height - bottom + 5,
                    Math.Max(44, slotWidth),
                    18,
                    HorizontalAlignment.Center,
                    VerticalAlignment.Top);
            }
        }
    }
}
