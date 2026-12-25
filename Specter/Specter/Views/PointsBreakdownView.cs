using System.Globalization;
using Microsoft.Maui.Layouts;
using Specter.Models;
using Specter.Services;

namespace Specter.Views;

public sealed class PointsBreakdownView : ContentView
{
    private static readonly string[] Palette =
    [
        "PointRuleColor0", "PointRuleColor1", "PointRuleColor2", "PointRuleColor3",
        "PointRuleColor4", "PointRuleColor5", "PointRuleColor6", "PointRuleColor7"
    ];
    private readonly bool _collapsible;
    private readonly bool _compactUnearned;
    private readonly Label _total = new() { Style = GetStyle("PointBreakdownTotalStyle") };
    private readonly FlexLayout _comparison = new() { Direction = FlexDirection.Row,
        Wrap = FlexWrap.Wrap, JustifyContent = FlexJustify.Center, AlignItems = FlexAlignItems.Center };
    private readonly Grid _stacked = new() { HeightRequest = 14, ColumnSpacing = 1,
        BackgroundColor = GetColor("PointBreakdownTrack") };
    private readonly Button _toggle = new() { Style = GetStyle("PointBreakdownToggleStyle") };
    private readonly VerticalStackLayout _cards = new() { Spacing = 6 };
    private readonly VerticalStackLayout _content = new() { Spacing = 8 };
    private IReadOnlyList<RulePointBreakdown> _awards = [];
    private IReadOnlyList<TodayRuleProgress> _progress = [];
    private IReadOnlyList<RewardStatOption> _stats = [];
    private int _points;
    private int _previous;
    private double _average;
    private bool _expanded;
    private double _absolutePoints;

    public PointsBreakdownView(bool collapsible, bool expanded = true,
        bool compactUnearned = false)
    {
        _collapsible = collapsible;
        _compactUnearned = compactUnearned;
        _expanded = expanded;
        _toggle.IsVisible = collapsible;
        _toggle.Clicked += (_, _) =>
        {
            _expanded = !_expanded;
            Render();
        };
        _content.Children.Add(_total);
        _content.Children.Add(_comparison);
        _content.Children.Add(_stacked);
        _content.Children.Add(_toggle);
        _content.Children.Add(_cards);
        Content = new Frame { Style = GetStyle("PointBreakdownPanelStyle"), Content = _content };
        Render();
    }

    public async Task LoadAsync(ClientDatabaseService database, PointsService points,
        string username, DateTime date)
    {
        date = date.Date;
        DateTime first = new(date.Year, date.Month, 1);
        DateTime last = first.AddMonths(1).AddDays(-1);
        if (last > DateTime.Today) last = DateTime.Today;
        DateTime start = date.AddDays(-1) < first ? date.AddDays(-1) : first;
        var days = await points.GetDailyTotalsAsync(database, username, start, last);
        _previous = days.FirstOrDefault(day => day.Date == date.AddDays(-1))?.Points ?? 0;
        var monthDays = days.Where(day => day.Date >= first && day.Date <= last).ToList();
        _average = monthDays.Count == 0 ? 0 : monthDays.Average(day => day.Points);
        _awards = await points.GetDayBreakdownAsync(database, username, date);
        _progress = await points.GetDayRuleProgressAsync(database, username, date);
        _stats = await points.GetStatOptionsAsync(database, username);
        _points = _awards.Sum(item => item.Points);
        Render();
    }

    public void ApplyLocalizedStrings() => Render();

    private static Style GetStyle(string key) => (Style)Application.Current!.Resources[key];
    private static Color GetColor(string key) => (Color)Application.Current!.Resources[key];
    private static double Number(string value) => double.TryParse(value, NumberStyles.Float,
        CultureInfo.InvariantCulture, out double number) ? number : 0;
    private string Name(string code) => _stats.FirstOrDefault(item => item.Code == code)?.Name
        ?? AppStrings.RewardStatName(code);
    private static Color RuleColor(int? id, int points) => points < 0
        ? GetColor("PointBreakdownNegative")
        : id.HasValue ? GetColor(Palette[id.Value % Palette.Length])
        : GetColor("PointBreakdownOther");

    private void Render()
    {
        _content.FlowDirection = AppLayout.CurrentFlowDirection;
        _total.Text = AppStrings.CalendarPointsBadge(_points);
        _comparison.Children.Clear();
        AddComparison(AppStrings.PointBreakdownComparisonAverage(_points - _average), _points - _average);
        _comparison.Children.Add(new Label { Text = AppStrings.PointBreakdownSeparator,
            Style = GetStyle("PointBreakdownMutedStyle"), Margin = new Thickness(5, 0) });
        AddComparison(AppStrings.PointBreakdownComparisonPrevious(_points - _previous), _points - _previous);
        _toggle.Text = AppStrings.PointBreakdownExpand(_expanded);
        _cards.IsVisible = !_collapsible || _expanded;
        RenderStacked();
        _cards.Children.Clear();
        if (!_cards.IsVisible) return;
        var rendered = new HashSet<int>();
        var earned = _compactUnearned
            ? _progress.Where(item => item.AwardedPoints != 0).ToList()
            : _progress.ToList();
        var currentRuleIds = _progress.Select(item => item.Rule.Id).ToHashSet();
        foreach (var item in earned)
        {
            if (!rendered.Add(item.Rule.Id)) continue;
            if (item.Rule.RuleType == RewardRuleTypes.DailyGoal)
            {
                var group = _progress.Where(other => other.Rule.RuleType == RewardRuleTypes.DailyGoal &&
                    other.Rule.StatCode == item.Rule.StatCode &&
                    other.Rule.TargetCount == item.Rule.TargetCount).ToList();
                var displayed = _compactUnearned
                    ? group.Where(other => other.AwardedPoints != 0).ToList()
                    : group;
                foreach (var other in displayed)
                    rendered.Add(other.Rule.Id);
                _cards.Children.Add(GoalCard(displayed, group));
            }
            else _cards.Children.Add(RuleCard(item));
        }
        foreach (var group in _awards.Where(item => item.RuleId.HasValue &&
            !currentRuleIds.Contains(item.RuleId.Value)).GroupBy(item => item.RuleId!.Value)
            .Where(group => !_compactUnearned || group.Sum(item => item.Points) != 0))
            _cards.Children.Add(OldRuleCard(group.ToList()));
        var otherAwards = _awards.Where(item => item.RuleId == null).ToList();
        if (otherAwards.Count > 0 &&
            (!_compactUnearned || otherAwards.Sum(item => item.Points) != 0))
            _cards.Children.Add(OtherCard(otherAwards));
        var notEarned = _compactUnearned
            ? _progress.Where(item => item.AwardedPoints == 0)
            .Select(item => AppStrings.PointBreakdownName(item.Rule.RuleType,
                Name(item.Rule.StatCode), Name(item.Rule.DenominatorStatCode)))
            .ToList() : new List<string>();
        if (notEarned.Count > 0)
            _cards.Children.Add(new Label
            {
                Style = GetStyle("PointBreakdownMutedStyle"),
                Text = AppStrings.PointBreakdownNotEarnedToday(
                    string.Join(" " + AppStrings.PointBreakdownSeparator + " ", notEarned))
            });
    }

    private void AddComparison(string text, double difference)
    {
        _comparison.Children.Add(new Label { Text = text,
            Style = GetStyle("PointBreakdownMutedStyle"),
            TextColor = difference > 0 ? GetColor("PointBreakdownPositive")
                : difference < 0 ? GetColor("PointBreakdownNegative")
                : GetColor("PointBreakdownMuted") });
    }

    private void RenderStacked()
    {
        _stacked.Children.Clear();
        _stacked.ColumnDefinitions.Clear();
        _stacked.FlowDirection = AppLayout.CurrentFlowDirection;
        var groups = _awards.GroupBy(item => item.RuleId)
            .Select(group => (Id: group.Key, Points: group.Sum(item => item.Points)))
            .Where(group => group.Points != 0)
            .OrderBy(group => group.Id ?? int.MaxValue).ToList();
        _absolutePoints = groups.Sum(group => Math.Abs((double)group.Points));
        for (int index = 0; index < groups.Count; index++)
        {
            var group = groups[index];
            _stacked.ColumnDefinitions.Add(new ColumnDefinition(
                new GridLength(Math.Abs((double)group.Points), GridUnitType.Star)));
            _stacked.Add(new BoxView { Color = RuleColor(group.Id, group.Points) }, index, 0);
        }
    }

    private Frame RuleCard(TodayRuleProgress item)
    {
        int points = _awards.Where(award => award.RuleId == item.Rule.Id).Sum(award => award.Points);
        var color = RuleColor(item.Rule.Id, points);
        var body = new VerticalStackLayout { Spacing = 4 };
        string name = AppStrings.PointBreakdownName(item.Rule.RuleType,
            Name(item.Rule.StatCode), Name(item.Rule.DenominatorStatCode));
        string calculation = AppStrings.PointBreakdownCalculation(item.Rule.RuleType,
            item.Units, item.Rule.PointsPerUnit, item.Rule.Percentage,
            item.Rule.PointsPerPercentagePoint, item.DenominatorCount,
            item.Rule.TargetCount, item.Rule.TargetPercentage);
        AddRuleBody(body, item.Rule.Id, name, points, calculation, color,
            item.Rule.IsEnabled, item.CalculatedPoints);
        if (item.Rule.RuleType is RewardRuleTypes.Ratio or RewardRuleTypes.PercentOfStat)
            AddRatioProgress(body, item.Rule.RuleType == RewardRuleTypes.Ratio
                ? item.DenominatorCount == 0 ? 0 : 100.0 * item.Units / item.DenominatorCount
                : Number(item.Rule.Percentage),
                item.Rule.RuleType == RewardRuleTypes.Ratio
                    ? AppStrings.PointBreakdownRatio(item.Units, item.DenominatorCount,
                        item.DenominatorCount == 0 ? 0 : 100.0 * item.Units / item.DenominatorCount)
                    : AppStrings.PointBreakdownPercent(item.Units, item.Rule.Percentage), color);
        return new Frame { Style = GetStyle("PointBreakdownCardStyle"), Content = body };
    }

    private Frame GoalCard(IReadOnlyList<TodayRuleProgress> earned,
        IReadOnlyList<TodayRuleProgress> all)
    {
        var body = new VerticalStackLayout { Spacing = 7 };
        foreach (var item in earned)
        {
            int points = _awards.Where(award => award.RuleId == item.Rule.Id).Sum(award => award.Points);
            AddRuleBody(body, item.Rule.Id, Name(item.Rule.StatCode), points,
                AppStrings.PointBreakdownCalculation(item.Rule.RuleType, item.Units,
                    item.Rule.PointsPerUnit, item.Rule.Percentage,
                    item.Rule.PointsPerPercentagePoint, item.DenominatorCount,
                    item.Rule.TargetCount, item.Rule.TargetPercentage),
                RuleColor(item.Rule.Id, points), item.Rule.IsEnabled, item.CalculatedPoints);
        }
        AddGoalTrack(body, all.Select(item =>
            (item.Rule.Id, item.Rule.TargetPercentage, item.Units, item.Rule.TargetCount,
                _awards.Where(award => award.RuleId == item.Rule.Id).Sum(award => award.Points))).ToList());
        return new Frame { Style = GetStyle("PointBreakdownCardStyle"), Content = body };
    }

    private Frame OldRuleCard(IReadOnlyList<RulePointBreakdown> items)
    {
        var item = items[0];
        int points = items.Sum(x => x.Points);
        var color = RuleColor(item.RuleId, points);
        var body = new VerticalStackLayout { Spacing = 4 };
        AddRuleBody(body, item.RuleId,
            AppStrings.PointBreakdownName(item.RuleType, Name(item.StatCode),
                Name(item.DenominatorStatCode)), points,
            string.Join(Environment.NewLine, items.Select(x =>
                AppStrings.PointBreakdownCalculation(x.RuleType, x.Units, x.PointsPerUnit,
                    x.Percentage, x.PointsPerPercentagePoint, x.DenominatorCount,
                    x.TargetCount, x.TargetPercentage))), color, true, points);
        if (item.RuleType == RewardRuleTypes.DailyGoal)
            AddGoalTrack(body, [(item.RuleId ?? 0, item.TargetPercentage,
                item.Units, item.TargetCount, points)]);
        else if (item.RuleType is RewardRuleTypes.Ratio or RewardRuleTypes.PercentOfStat)
            AddRatioProgress(body, item.RuleType == RewardRuleTypes.Ratio
                ? item.DenominatorCount == 0 ? 0 : 100.0 * item.Units / item.DenominatorCount
                : Number(item.Percentage),
                item.RuleType == RewardRuleTypes.Ratio
                    ? AppStrings.PointBreakdownRatio(item.Units, item.DenominatorCount,
                        item.DenominatorCount == 0 ? 0 : 100.0 * item.Units / item.DenominatorCount)
                    : AppStrings.PointBreakdownPercent(item.Units, item.Percentage), color);
        return new Frame { Style = GetStyle("PointBreakdownCardStyle"), Content = body };
    }

    private Frame OtherCard(IReadOnlyList<RulePointBreakdown> items)
    {
        int points = items.Sum(item => item.Points);
        var body = new VerticalStackLayout { Spacing = 4 };
        AddRuleBody(body, null, AppStrings.PointBreakdownOther, points,
            string.Join(Environment.NewLine, items.Select(item =>
                AppStrings.CalendarUnassignedPoints(Name(item.StatCode), item.Points))),
            RuleColor(null, points), true, points);
        return new Frame { Style = GetStyle("PointBreakdownCardStyle"), Content = body };
    }

    private void AddRuleBody(VerticalStackLayout body, int? ruleId, string name,
        int points, string calculation, Color color, bool enabled, int calculated)
    {
        var heading = new Grid { ColumnSpacing = 7, ColumnDefinitions =
        {
            new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star),
            new ColumnDefinition(GridLength.Auto)
        } };
        heading.Add(new Frame { Style = GetStyle("PointBreakdownDotStyle"),
            BackgroundColor = color, VerticalOptions = LayoutOptions.Center }, 0, 0);
        heading.Add(new Label { Text = enabled ? name : name + AppStrings.PointBreakdownDisabledSuffix,
            Style = GetStyle("PointBreakdownNameStyle"), VerticalOptions = LayoutOptions.Center }, 1, 0);
        heading.Add(new Label { Text = AppLayout.FixedText(points),
            Style = GetStyle("PointBreakdownValueStyle"), TextColor = color,
            VerticalOptions = LayoutOptions.Center }, 2, 0);
        body.Children.Add(heading);
        var share = new Grid { ColumnSpacing = 6, ColumnDefinitions =
        {
            new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto)
        } };
        share.Add(new ProgressBar { Style = GetStyle("PointBreakdownProgressStyle"),
            ProgressColor = color, Progress = _absolutePoints == 0 ? 0 :
                Math.Clamp(Math.Abs((double)points) / _absolutePoints, 0, 1),
            VerticalOptions = LayoutOptions.Center }, 0, 0);
        share.Add(new Label { Style = GetStyle("PointBreakdownMutedStyle"),
            Text = AppStrings.PointBreakdownShare(_absolutePoints == 0 ? 0 :
                100.0 * Math.Abs((double)points) / _absolutePoints) }, 1, 0);
        body.Children.Add(share);
        body.Children.Add(new Label { Style = GetStyle("PointBreakdownMutedStyle"),
            Text = calculation });
        if (calculated != points)
            body.Children.Add(new Label { Style = GetStyle("PointBreakdownMutedStyle"),
                Text = AppStrings.PointBreakdownCalculated(calculated, points) });
    }

    private static void AddRatioProgress(VerticalStackLayout body, double percent,
        string text, Color color)
    {
        body.Children.Add(new ProgressBar { Style = GetStyle("PointBreakdownProgressStyle"),
            ProgressColor = color, Progress = Math.Clamp(percent / 100, 0, 1) });
        body.Children.Add(new Label { Style = GetStyle("PointBreakdownMutedStyle"), Text = text });
    }

    private static void AddGoalTrack(VerticalStackLayout body,
        IReadOnlyList<(int Id, string Threshold, int Units, int Target, int Points)> goals)
    {
        if (goals.Count == 0) return;
        int units = goals[0].Units, target = goals[0].Target;
        var track = new AbsoluteLayout { HeightRequest = 20,
            BackgroundColor = GetColor("PointBreakdownCard") };
        var progress = new ProgressBar { Style = GetStyle("PointBreakdownProgressStyle"),
            ProgressColor = goals.Count == 1
                ? RuleColor(goals[0].Id, goals[0].Points)
                : GetColor("PointBreakdownTotal"),
            FlowDirection = AppLayout.CurrentFlowDirection,
            Progress = target <= 0 ? 0 : Math.Clamp((double)units / target, 0, 1) };
        AbsoluteLayout.SetLayoutBounds(progress, new Rect(0, 4, 1, 7));
        AbsoluteLayout.SetLayoutFlags(progress, AbsoluteLayoutFlags.WidthProportional);
        track.Children.Add(progress);
        var labels = new FlexLayout { Direction = FlexDirection.Row, Wrap = FlexWrap.Wrap };
        foreach (var goal in goals)
        {
            double threshold = Number(goal.Threshold);
            bool hasThreshold = decimal.TryParse(goal.Threshold, NumberStyles.Float,
                CultureInfo.InvariantCulture, out decimal thresholdValue);
            bool reached = goal.Target > 0 && hasThreshold &&
                (decimal)goal.Units * 100 >= (decimal)goal.Target * thresholdValue;
            var color = reached ? RuleColor(goal.Id, goal.Points) : GetColor("PointBreakdownMuted");
            var marker = new BoxView { Color = color, WidthRequest = 3, HeightRequest = 16 };
            double position = Math.Clamp(threshold / 100, 0, 1);
            if (AppLayout.IsRightToLeft) position = 1 - position;
            AbsoluteLayout.SetLayoutBounds(marker, new Rect(position, 0, 3, 16));
            AbsoluteLayout.SetLayoutFlags(marker, AbsoluteLayoutFlags.PositionProportional);
            track.Children.Add(marker);
            labels.Children.Add(new Label { Style = GetStyle("PointBreakdownMutedStyle"),
                Text = AppStrings.PointBreakdownGoalMarker(goal.Threshold, reached),
                TextColor = color, Margin = new Thickness(0, 0, 10, 0) });
        }
        body.Children.Add(track);
        body.Children.Add(labels);
    }
}
