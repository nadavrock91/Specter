using System.Globalization;
using Microsoft.Maui.Storage;
using Specter.Models;
using Specter.Services;

namespace Specter.Views;

public enum LeadListViewMode
{
    List,
    Board
}

public enum LeadBoardGroupingMode
{
    ScheduledDate,
    LastCalled,
    ClosingChance,
    Category
}

public static class LeadBoardPreferences
{
    public const string ListCode = "list";
    public const string BoardCode = "board";
    public const string ScheduledDateCode = "scheduled_date";
    public const string LastCalledCode = "last_called";
    public const string ClosingChanceCode = "closing_chance";
    public const string CategoryCode = "category";

    public static LeadListViewMode GetViewMode(string scope) =>
        Preferences.Get($"lead_view_{scope}", BoardCode) == BoardCode
            ? LeadListViewMode.Board
            : LeadListViewMode.List;

    public static void SetViewMode(string scope, LeadListViewMode mode) =>
        Preferences.Set(
            $"lead_view_{scope}",
            mode == LeadListViewMode.Board ? BoardCode : ListCode);

    public static LeadBoardGroupingMode GetGroupingMode(string scope) =>
        Preferences.Get($"lead_group_{scope}", ScheduledDateCode) switch
        {
            LastCalledCode => LeadBoardGroupingMode.LastCalled,
            ClosingChanceCode => LeadBoardGroupingMode.ClosingChance,
            CategoryCode => LeadBoardGroupingMode.Category,
            _ => LeadBoardGroupingMode.ScheduledDate
        };

    public static void SetGroupingMode(string scope, LeadBoardGroupingMode mode) =>
        Preferences.Set($"lead_group_{scope}", GetGroupingCode(mode));

    public static string GetGroupingCode(LeadBoardGroupingMode mode) => mode switch
    {
        LeadBoardGroupingMode.LastCalled => LastCalledCode,
        LeadBoardGroupingMode.ClosingChance => ClosingChanceCode,
        LeadBoardGroupingMode.Category => CategoryCode,
        _ => ScheduledDateCode
    };
}

public sealed class LeadBoardViewControls : ContentView
{
    private readonly string _preferenceScope;
    private readonly List<LeadBoardGroupingMode> _allowedGroupings;
    private readonly Button _listButton;
    private readonly Button _boardButton;
    private readonly Label _groupByLabel;
    private readonly Picker _groupingPicker;
    private bool _isUpdating;

    public LeadListViewMode ViewMode { get; private set; }
    public LeadBoardGroupingMode GroupingMode { get; private set; }
    public event Action? Changed;

    public LeadBoardViewControls(
        string preferenceScope,
        IReadOnlyList<LeadBoardGroupingMode>? allowedGroupings = null)
    {
        _preferenceScope = preferenceScope;
        _allowedGroupings = allowedGroupings?.Distinct().ToList()
            ?? Enum.GetValues<LeadBoardGroupingMode>().ToList();
        if (_allowedGroupings.Count == 0)
            throw new ArgumentException(
                "At least one board grouping must be allowed.",
                nameof(allowedGroupings));
        ViewMode = LeadBoardPreferences.GetViewMode(preferenceScope);
        GroupingMode = LeadBoardPreferences.GetGroupingMode(preferenceScope);
        if (!_allowedGroupings.Contains(GroupingMode))
        {
            GroupingMode = _allowedGroupings[0];
            LeadBoardPreferences.SetGroupingMode(preferenceScope, GroupingMode);
        }

        _listButton = CreateModeButton();
        _listButton.Clicked += (_, _) => SetViewMode(LeadListViewMode.List);
        _boardButton = CreateModeButton();
        _boardButton.Clicked += (_, _) => SetViewMode(LeadListViewMode.Board);
        _groupByLabel = new Label
        {
            TextColor = Color.FromArgb("#AAAAAA"),
            VerticalTextAlignment = TextAlignment.Center
        };
        _groupingPicker = new Picker
        {
            WidthRequest = 190,
            BackgroundColor = Color.FromArgb("#2A2A3E"),
            TextColor = Colors.White,
            TitleColor = Color.FromArgb("#888")
        };
        _groupingPicker.SelectedIndexChanged += (_, _) => OnGroupingChanged();

        Content = new HorizontalStackLayout
        {
            Spacing = 8,
            Children = { _boardButton, _listButton, _groupByLabel, _groupingPicker }
        };
        ApplyLocalizedStrings();
        UpdateState();
    }

    public void ApplyLocalizedStrings()
    {
        _isUpdating = true;
        _listButton.Text = AppStrings.ListView;
        _boardButton.Text = AppStrings.BoardView;
        _groupByLabel.Text = AppStrings.GroupBy;
        _groupingPicker.Items.Clear();
        foreach (var grouping in _allowedGroupings)
            _groupingPicker.Items.Add(GetGroupingName(grouping));
        _groupingPicker.SelectedIndex = _allowedGroupings.IndexOf(GroupingMode);
        _isUpdating = false;
        UpdateState();
    }

    private void SetViewMode(LeadListViewMode mode)
    {
        if (ViewMode == mode) return;
        ViewMode = mode;
        LeadBoardPreferences.SetViewMode(_preferenceScope, mode);
        UpdateState();
        Changed?.Invoke();
    }

    private void OnGroupingChanged()
    {
        if (_isUpdating || _groupingPicker.SelectedIndex < 0) return;
        GroupingMode = _allowedGroupings[_groupingPicker.SelectedIndex];
        LeadBoardPreferences.SetGroupingMode(_preferenceScope, GroupingMode);
        Changed?.Invoke();
    }

    private static string GetGroupingName(LeadBoardGroupingMode grouping) => grouping switch
    {
        LeadBoardGroupingMode.LastCalled => AppStrings.GroupByLastCalled,
        LeadBoardGroupingMode.ClosingChance => AppStrings.GroupByClosingChance,
        LeadBoardGroupingMode.Category => AppStrings.GroupByCategory,
        _ => AppStrings.GroupByScheduledDate
    };

    private void UpdateState()
    {
        bool board = ViewMode == LeadListViewMode.Board;
        _listButton.BackgroundColor = board
            ? Color.FromArgb("#424242")
            : Color.FromArgb("#1565C0");
        _boardButton.BackgroundColor = board
            ? Color.FromArgb("#1565C0")
            : Color.FromArgb("#424242");
        _groupByLabel.IsVisible = board;
        _groupingPicker.IsVisible = board;
    }

    private static Button CreateModeButton() => new()
    {
        FontSize = 12,
        HeightRequest = 36,
        Padding = new Thickness(12, 0),
        TextColor = Colors.White,
        CornerRadius = 6
    };
}

public sealed class LeadBoard : ContentView
{
    private const double MinimumColumnWidth = 260;
    private const double MaximumColumnWidth = 340;
    private const double ColumnSpacing = 12;
    private const double OverflowEndPadding = 16;
    private readonly HorizontalStackLayout _columns;
    private readonly ScrollView _boardScroll;
    private readonly List<Frame> _columnFrames = new();
    private FlowDirection? _lastRenderedDirection;

    public LeadBoard(bool horizontalOnly = false)
    {
        _columns = new HorizontalStackLayout
        {
            Spacing = ColumnSpacing,
            Padding = new Thickness(0, 0, 0, 16),
            VerticalOptions = LayoutOptions.Start
        };
        _boardScroll = new ScrollView
        {
            Orientation = horizontalOnly ? ScrollOrientation.Horizontal : ScrollOrientation.Both,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Always,
            VerticalScrollBarVisibility = horizontalOnly
                ? ScrollBarVisibility.Never : ScrollBarVisibility.Always,
            VerticalOptions = horizontalOnly ? LayoutOptions.Start : LayoutOptions.Fill,
            Content = _columns
        };
        Content = _boardScroll;
        VerticalOptions = horizontalOnly ? LayoutOptions.Start : LayoutOptions.Fill;
        _boardScroll.SizeChanged += (_, _) => UpdateColumnWidths();
        _boardScroll.Loaded += (_, _) =>
        {
            if (AppLayout.IsRightToLeft)
                AppLayout.ScrollToFlowStart(_boardScroll, _columns);
        };
    }

    public void Render(
        IReadOnlyList<Client> clients,
        IReadOnlyList<ClientCategory> categories,
        LeadBoardGroupingMode groupingMode,
        Func<Client, View> createCard)
    {
        FlowDirection direction = AppLayout.CurrentFlowDirection;
        bool directionChanged = _lastRenderedDirection != direction;
        double horizontalOffset = _boardScroll.ScrollX;
        double verticalOffset = _boardScroll.ScrollY;
        _columns.Children.Clear();
        _columnFrames.Clear();
        foreach (var group in BuildGroups(clients, categories, groupingMode))
        {
            var cards = new VerticalStackLayout { Spacing = 8 };
            foreach (var client in group.Clients
                         .OrderByDescending(client => client.ClosingChance)
                         .ThenBy(client => client.Name, StringComparer.OrdinalIgnoreCase)
                         .ThenBy(client => client.Id))
            {
                cards.Children.Add(createCard(client));
            }

            var columnContent = new VerticalStackLayout
            {
                Spacing = 8
            };
            columnContent.Children.Add(new Label
            {
                Text = AppStrings.BoardColumnHeader(group.Name, group.Clients.Count),
                TextColor = Colors.White,
                FontAttributes = FontAttributes.Bold,
                FontSize = 14
            });
            columnContent.Children.Add(cards);

            var column = new Frame
            {
                WidthRequest = MaximumColumnWidth,
                Padding = new Thickness(10),
                BackgroundColor = Color.FromArgb("#202035"),
                BorderColor = Color.FromArgb("#424242"),
                CornerRadius = 8,
                HasShadow = false,
                VerticalOptions = LayoutOptions.Start,
                Content = columnContent
            };
            _columnFrames.Add(column);
            _columns.Children.Add(column);
        }
        UpdateColumnWidths();
        _lastRenderedDirection = direction;
        Dispatcher.Dispatch(async () =>
        {
            if (directionChanged)
            {
                AppLayout.ScrollToFlowStart(_boardScroll, _columns);
                return;
            }
            await _boardScroll.ScrollToAsync(
                horizontalOffset,
                verticalOffset,
                animated: false);
        });
    }

    private void UpdateColumnWidths()
    {
        int columnCount = _columnFrames.Count;
        double availableWidth = _boardScroll.Width;
        if (columnCount == 0 || availableWidth <= 0)
            return;

        double totalSpacing = ColumnSpacing * Math.Max(0, columnCount - 1);
        double widthAtMinimum = MinimumColumnWidth * columnCount + totalSpacing;
        bool columnsFit = widthAtMinimum <= availableWidth;
        double columnWidth = columnsFit
            ? Math.Clamp(
                (availableWidth - totalSpacing) / columnCount,
                MinimumColumnWidth,
                MaximumColumnWidth)
            : MinimumColumnWidth;

        double horizontalPadding = columnsFit ? 0 : OverflowEndPadding;
        _columns.Padding = new Thickness(
            horizontalPadding,
            0,
            horizontalPadding,
            16);
        foreach (var column in _columnFrames)
            column.WidthRequest = columnWidth;
    }

    private static IReadOnlyList<LeadBoardGroup> BuildGroups(
        IReadOnlyList<Client> clients,
        IReadOnlyList<ClientCategory> categories,
        LeadBoardGroupingMode groupingMode) => groupingMode switch
        {
            LeadBoardGroupingMode.LastCalled => BuildLastCalledGroups(clients),
            LeadBoardGroupingMode.ClosingChance => BuildClosingChanceGroups(clients),
            LeadBoardGroupingMode.Category => BuildCategoryGroups(clients, categories),
            _ => BuildScheduledDateGroups(clients)
        };

    private static IReadOnlyList<LeadBoardGroup> BuildScheduledDateGroups(
        IReadOnlyList<Client> clients)
    {
        DateTime today = DateTime.Today;
        var groups = new List<LeadBoardGroup>
        {
            new(AppStrings.Overdue, clients.Where(client =>
                client.ScheduledDate.HasValue &&
                client.ScheduledDate.Value.Date < today).ToList()),
            new(AppStrings.Today, clients.Where(client =>
                client.ScheduledDate?.Date == today).ToList())
        };

        foreach (DateTime date in clients
                     .Where(client => client.ScheduledDate?.Date > today)
                     .Select(client => client.ScheduledDate!.Value.Date)
                     .Distinct()
                     .OrderBy(date => date))
        {
            groups.Add(new LeadBoardGroup(
                AppLayout.FixedText(date.ToString(
                    "dd/MM/yyyy", CultureInfo.InvariantCulture)),
                clients.Where(client => client.ScheduledDate?.Date == date).ToList()));
        }

        groups.Add(new LeadBoardGroup(
            AppStrings.NoDate,
            clients.Where(client => !client.ScheduledDate.HasValue).ToList()));
        return groups;
    }

    private static IReadOnlyList<LeadBoardGroup> BuildLastCalledGroups(
        IReadOnlyList<Client> clients)
    {
        return
        [
            AgingGroup(LeadAgingBucket.Today, AppStrings.LastCalledToday),
            AgingGroup(LeadAgingBucket.OneDay, AppStrings.LastCalledOneDayAgo),
            AgingGroup(LeadAgingBucket.TwoToThreeDays, AppStrings.LastCalledTwoToThreeDaysAgo),
            AgingGroup(LeadAgingBucket.FourToSixDays, AppStrings.LastCalledFourToSixDaysAgo),
            AgingGroup(LeadAgingBucket.SevenOrMoreDays, AppStrings.LastCalledSevenPlusDaysAgo),
            new LeadBoardGroup(
                AppStrings.Never,
                clients.Where(client => !client.LastCalledDate.HasValue).ToList())
        ];

        LeadBoardGroup AgingGroup(LeadAgingBucket bucket, string name) => new(
            name,
            clients.Where(client => client.LastCalledDate.HasValue &&
                ClientDatabaseService.GetLeadAging(client).Bucket == bucket).ToList());
    }

    private static IReadOnlyList<LeadBoardGroup> BuildClosingChanceGroups(
        IReadOnlyList<Client> clients)
    {
        return
        [
            ChanceGroup(AppStrings.ClosingChance75To100, 75, 100),
            ChanceGroup(AppStrings.ClosingChance50To74, 50, 74),
            ChanceGroup(AppStrings.ClosingChance25To49, 25, 49),
            ChanceGroup(AppStrings.ClosingChance0To24, 0, 24)
        ];

        LeadBoardGroup ChanceGroup(string name, int minimum, int maximum) => new(
            name,
            clients.Where(client =>
                client.ClosingChance >= minimum &&
                client.ClosingChance <= maximum).ToList());
    }

    private static IReadOnlyList<LeadBoardGroup> BuildCategoryGroups(
        IReadOnlyList<Client> clients,
        IReadOnlyList<ClientCategory> categories)
    {
        var groups = categories
            .OrderBy(category => category.Name, StringComparer.OrdinalIgnoreCase)
            .Select(category => new LeadBoardGroup(
                category.Name,
                clients.Where(client => client.CategoryId == category.Id).ToList()))
            .ToList();
        groups.Add(new LeadBoardGroup(
            AppStrings.NoCategory,
            clients.Where(client => !client.CategoryId.HasValue).ToList()));
        return groups;
    }

    private sealed record LeadBoardGroup(string Name, List<Client> Clients);
}
