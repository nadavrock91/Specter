using Specter.Models;
using Specter.Services;

namespace Specter.Views;

public class ObjectionsPage : LocalizedContentPage
{
    private readonly ClientDatabaseService _clientDb;
    private readonly string _username;
    private readonly Label _filterLabel = CreateHeading();
    private readonly Picker _filterPicker = new()
    {
        BackgroundColor = Color.FromArgb("#2A2A3E"),
        TextColor = Colors.White,
        TitleColor = Color.FromArgb("#AAAAAA")
    };
    private readonly Entry _searchEntry = new()
    {
        BackgroundColor = Color.FromArgb("#2A2A3E"),
        TextColor = Colors.White,
        PlaceholderColor = Color.FromArgb("#888888")
    };
    private readonly VerticalStackLayout _list = new() { Spacing = 10 };
    private List<ClientCategory> _categories = new();
    private List<ObjectionSummary> _summaries = new();
    private bool _allLeadTypes = true;
    private int? _categoryId;
    private bool _updatingFilter;

    public ObjectionsPage(ClientDatabaseService clientDb, string username)
    {
        _clientDb = clientDb;
        _username = username;
        BackgroundColor = Color.FromArgb("#1A1A2E");

        _searchEntry.TextChanged += (_, _) => RenderList();
        _filterPicker.SelectedIndexChanged += async (_, _) =>
        {
            if (_updatingFilter) return;
            _allLeadTypes = _filterPicker.SelectedIndex == 0;
            _categoryId = _filterPicker.SelectedIndex >= 2
                ? _categories[_filterPicker.SelectedIndex - 2].Id
                : null;
            await LoadSummariesAsync();
        };

        Content = new ScrollView
        {
            Content = new VerticalStackLayout
            {
                Padding = new Thickness(20),
                Spacing = 14,
                Children = { _filterLabel, _filterPicker, _searchEntry, _list }
            }
        };
        ApplyLocalizedStrings();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (!await WaitForAppearingNavigationAsync()) return;
        _categories = await _clientDb.GetCategoriesAsync(_username);
        PopulateFilter();
        await LoadSummariesAsync();
    }

    internal override async Task RefreshAfterSyncAsync()
    {
        await base.RefreshAfterSyncAsync();
        _categories = await _clientDb.GetCategoriesAsync(_username);
        PopulateFilter();
        await LoadSummariesAsync();
    }

    protected override void ApplyLocalizedStrings()
    {
        Title = AppStrings.ObjectionsTitle;
        _filterLabel.Text = AppStrings.LeadTypeFilter;
        _searchEntry.Placeholder = AppStrings.ObjectionSearchPlaceholder;
        PopulateFilter();
        RenderList();
    }

    private void PopulateFilter()
    {
        _updatingFilter = true;
        _filterPicker.Items.Clear();
        _filterPicker.Items.Add(AppStrings.AllLeadTypes);
        _filterPicker.Items.Add(AppStrings.NoLeadType);
        foreach (var category in _categories)
            _filterPicker.Items.Add(category.Name);
        _filterPicker.SelectedIndex = _allLeadTypes
            ? 0
            : _categoryId.HasValue
                ? _categories.FindIndex(category => category.Id == _categoryId.Value) + 2
                : 1;
        if (_filterPicker.SelectedIndex < 0)
        {
            _allLeadTypes = true;
            _categoryId = null;
            _filterPicker.SelectedIndex = 0;
        }
        _updatingFilter = false;
    }

    private async Task LoadSummariesAsync()
    {
        _summaries = await _clientDb.GetObjectionSummariesAsync(
            _username, _allLeadTypes, _categoryId);
        RenderList();
    }

    private void RenderList()
    {
        _list.Children.Clear();
        var visible = _summaries
            .Where(summary => ObjectionSearch.Matches(
                summary.Objection.Text, _searchEntry.Text))
            .ToList();
        if (visible.Count == 0)
        {
            _list.Children.Add(new Label
            {
                Text = AppStrings.NoObjectionsFound,
                TextColor = Color.FromArgb("#AAAAAA")
            });
            return;
        }

        foreach (var summary in visible)
            _list.Children.Add(CreateObjectionCard(summary));
    }

    private Frame CreateObjectionCard(ObjectionSummary summary)
    {
        var name = new Label
        {
            Text = summary.Objection.Text,
            FontSize = 17,
            FontAttributes = FontAttributes.Bold,
            TextColor = Colors.White,
            LineBreakMode = LineBreakMode.WordWrap
        };
        var counts = new Label
        {
            Text = AppStrings.ObjectionCounts(summary.LostCount, summary.PassedCount),
            TextColor = Color.FromArgb("#90CAF9")
        };
        var editButton = CreateActionButton(AppStrings.Edit);
        editButton.Clicked += async (_, _) => await RenameAsync(summary.Objection);
        var deleteButton = CreateActionButton(AppStrings.Delete);
        deleteButton.Clicked += async (_, _) => await DeleteAsync(summary.Objection);

        var content = new Grid
        {
            ColumnSpacing = 8,
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Auto)
            }
        };
        content.Add(new VerticalStackLayout
        {
            Spacing = 4,
            Children = { name, counts }
        }, 0, 0);
        content.Add(new HorizontalStackLayout
        {
            Spacing = 4,
            Children = { editButton, deleteButton }
        }, 1, 0);

        var card = new Frame
        {
            BackgroundColor = Color.FromArgb("#24243A"),
            BorderColor = Color.FromArgb("#424242"),
            CornerRadius = 8,
            Padding = new Thickness(12),
            HasShadow = false,
            Content = content
        };
        var tap = new TapGestureRecognizer();
        tap.Tapped += async (_, _) => await DiagnosticNavigation.PushAsync(Navigation,
            new ObjectionDetailPage(
                _clientDb,
                _username,
                summary.Objection,
                _allLeadTypes,
                _categoryId));
        card.GestureRecognizers.Add(tap);
        return card;
    }

    private async Task RenameAsync(Objection objection)
    {
        string? text = await DisplayPromptAsync(
            AppStrings.RenameObjection,
            AppStrings.ObjectionText,
            AppStrings.Save,
            AppStrings.Cancel,
            initialValue: objection.Text);
        if (string.IsNullOrWhiteSpace(text)) return;
        await _clientDb.RenameObjectionAsync(objection.Id, _username, text);
        await LoadSummariesAsync();
    }

    private async Task DeleteAsync(Objection objection)
    {
        int count = await _clientDb.GetObjectionEventCountAsync(objection.Id, _username);
        bool delete = await DisplayAlert(
            AppStrings.DeleteObjectionTitle,
            AppStrings.DeleteObjectionMessage(objection.Text, count),
            AppStrings.Delete,
            AppStrings.Cancel);
        if (!delete) return;
        await _clientDb.DeleteObjectionAsync(objection.Id, _username);
        await LoadSummariesAsync();
    }

    private static Label CreateHeading() => new()
    {
        FontSize = 17,
        FontAttributes = FontAttributes.Bold,
        TextColor = Colors.White
    };

    internal static Button CreateActionButton(string text) => new()
    {
        Text = text,
        FontSize = 11,
        HeightRequest = 34,
        Padding = new Thickness(8, 0),
        BackgroundColor = Color.FromArgb("#424242"),
        TextColor = Colors.White,
        CornerRadius = 6
    };
}

public class ObjectionDetailPage : LocalizedContentPage
{
    private readonly ClientDatabaseService _clientDb;
    private readonly string _username;
    private readonly Objection _objection;
    private readonly bool _allLeadTypes;
    private readonly int? _categoryId;
    private readonly VerticalStackLayout _content = new()
    {
        Padding = new Thickness(20),
        Spacing = 14
    };
    private List<ObjectionResponseEffectiveness> _effectiveness = new();
    private List<ObjectionLeadTypeCount> _leadTypeCounts = new();

    public ObjectionDetailPage(
        ClientDatabaseService clientDb,
        string username,
        Objection objection,
        bool allLeadTypes,
        int? categoryId)
    {
        _clientDb = clientDb;
        _username = username;
        _objection = objection;
        _allLeadTypes = allLeadTypes;
        _categoryId = categoryId;
        BackgroundColor = Color.FromArgb("#1A1A2E");
        Content = new ScrollView { Content = _content };
        ApplyLocalizedStrings();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (!await WaitForAppearingNavigationAsync()) return;
        _effectiveness = await _clientDb.GetObjectionResponseEffectivenessAsync(
            _objection.Id, _username, _allLeadTypes, _categoryId);
        _leadTypeCounts = await _clientDb.GetObjectionLeadTypeCountsAsync(
            _objection.Id, _username);
        Render();
    }

    internal override async Task RefreshAfterSyncAsync()
    {
        await base.RefreshAfterSyncAsync();
        _effectiveness = await _clientDb.GetObjectionResponseEffectivenessAsync(
            _objection.Id, _username, _allLeadTypes, _categoryId);
        _leadTypeCounts = await _clientDb.GetObjectionLeadTypeCountsAsync(
            _objection.Id, _username);
        Render();
    }

    protected override void ApplyLocalizedStrings() => Render();

    private void Render()
    {
        Title = AppStrings.ObjectionDetailsTitle(_objection.Text);
        _content.Children.Clear();
        _content.Children.Add(CreateSectionHeading(AppStrings.CountsByLeadType));
        foreach (var count in _leadTypeCounts)
        {
            string leadType = count.CategoryName ?? AppStrings.NoLeadType;
            _content.Children.Add(new Label
            {
                Text = $"{leadType}: {AppStrings.ObjectionCounts(count.LostCount, count.PassedCount)}",
                TextColor = Colors.White
            });
        }

        _content.Children.Add(CreateSectionHeading(AppStrings.ResponseEffectiveness));
        if (_effectiveness.Count == 0)
        {
            _content.Children.Add(new Label
            {
                Text = AppStrings.NoResponsesRecorded,
                TextColor = Color.FromArgb("#AAAAAA")
            });
            return;
        }

        foreach (var effectiveness in _effectiveness)
            _content.Children.Add(CreateEffectivenessCard(effectiveness));
    }

    private Frame CreateEffectivenessCard(ObjectionResponseEffectiveness effectiveness)
    {
        string responseText = effectiveness.Response?.Text ?? AppStrings.NoResponse;
        var details = new VerticalStackLayout
        {
            Spacing = 5,
            Children =
            {
                new Label
                {
                    Text = responseText,
                    TextColor = Colors.White,
                    FontSize = 16,
                    FontAttributes = FontAttributes.Bold,
                    LineBreakMode = LineBreakMode.WordWrap
                },
                new Label
                {
                    Text = AppStrings.ResponseEffectivenessCounts(
                        effectiveness.WorkedCount,
                        effectiveness.DidntWorkCount,
                        effectiveness.WorkedRate),
                    TextColor = Color.FromArgb("#90CAF9")
                }
            }
        };
        if (effectiveness.IsLowData)
        {
            details.Children.Add(new Label
            {
                Text = AppStrings.LowData,
                TextColor = Color.FromArgb("#AAAAAA"),
                FontSize = 12
            });
        }

        if (effectiveness.Response != null)
        {
            var edit = ObjectionsPage.CreateActionButton(AppStrings.Edit);
            edit.Clicked += async (_, _) => await RenameResponseAsync(effectiveness.Response);
            var merge = ObjectionsPage.CreateActionButton(AppStrings.Merge);
            merge.Clicked += async (_, _) => await MergeResponseAsync(effectiveness.Response);
            var delete = ObjectionsPage.CreateActionButton(AppStrings.Delete);
            delete.Clicked += async (_, _) => await DeleteResponseAsync(effectiveness.Response);
            details.Children.Add(new HorizontalStackLayout
            {
                Spacing = 5,
                Children = { edit, merge, delete }
            });
        }

        var card = new Frame
        {
            BackgroundColor = Color.FromArgb("#24243A"),
            BorderColor = Color.FromArgb("#424242"),
            CornerRadius = 8,
            Padding = new Thickness(12),
            HasShadow = false,
            Content = details
        };
        var tap = new TapGestureRecognizer();
        tap.Tapped += async (_, _) => await DiagnosticNavigation.PushAsync(Navigation,
            new ObjectionResponseHistoryPage(
                _clientDb,
                _username,
                _objection,
                effectiveness.Response,
                _allLeadTypes,
                _categoryId));
        card.GestureRecognizers.Add(tap);
        return card;
    }

    private async Task RenameResponseAsync(ObjectionResponse response)
    {
        string? text = await DisplayPromptAsync(
            AppStrings.RenameResponse,
            AppStrings.ResponseText,
            AppStrings.Save,
            AppStrings.Cancel,
            initialValue: response.Text);
        if (string.IsNullOrWhiteSpace(text)) return;
        await _clientDb.RenameObjectionResponseAsync(response.Id, _username, text);
        await ReloadAsync();
    }

    private async Task DeleteResponseAsync(ObjectionResponse response)
    {
        int count = await _clientDb.GetObjectionResponseEventCountAsync(
            response.Id, _username);
        bool delete = await DisplayAlert(
            AppStrings.DeleteResponseTitle,
            AppStrings.DeleteResponseMessage(response.Text, count),
            AppStrings.Delete,
            AppStrings.Cancel);
        if (!delete) return;
        await _clientDb.DeleteObjectionResponseAsync(response.Id, _username);
        await ReloadAsync();
    }

    private async Task MergeResponseAsync(ObjectionResponse source)
    {
        var targets = (await _clientDb.GetObjectionResponsesAsync(
            _username, _objection.Id))
            .Where(response => response.Id != source.Id)
            .ToList();
        if (targets.Count == 0)
        {
            await DisplayAlert(
                AppStrings.MergeResponse,
                AppStrings.NoMergeTargets,
                AppStrings.Ok);
            return;
        }

        string[] options = targets
            .Select((response, index) => $"{index + 1}. {response.Text}")
            .ToArray();
        string? choice = await DisplayActionSheet(
            AppStrings.MergeResponse,
            AppStrings.Cancel,
            null,
            options);
        int targetIndex = Array.IndexOf(options, choice);
        if (targetIndex < 0) return;
        var target = targets[targetIndex];
        bool merge = await DisplayAlert(
            AppStrings.MergeResponse,
            AppStrings.MergeResponseMessage(source.Text, target.Text),
            AppStrings.Merge,
            AppStrings.Cancel);
        if (!merge) return;
        await _clientDb.MergeObjectionResponsesAsync(
            source.Id, target.Id, _objection.Id, _username);
        await ReloadAsync();
    }

    private async Task ReloadAsync()
    {
        _effectiveness = await _clientDb.GetObjectionResponseEffectivenessAsync(
            _objection.Id, _username, _allLeadTypes, _categoryId);
        _leadTypeCounts = await _clientDb.GetObjectionLeadTypeCountsAsync(
            _objection.Id, _username);
        Render();
    }

    private static Label CreateSectionHeading(string text) => new()
    {
        Text = text,
        FontSize = 19,
        FontAttributes = FontAttributes.Bold,
        TextColor = Color.FromArgb("#1565C0")
    };
}

public class ObjectionResponseHistoryPage : LocalizedContentPage
{
    private readonly ClientDatabaseService _clientDb;
    private readonly string _username;
    private readonly Objection _objection;
    private readonly ObjectionResponse? _response;
    private readonly bool _allLeadTypes;
    private readonly int? _categoryId;
    private readonly VerticalStackLayout _content = new()
    {
        Padding = new Thickness(20),
        Spacing = 10
    };
    private List<ObjectionResponseHistory> _history = new();

    public ObjectionResponseHistoryPage(
        ClientDatabaseService clientDb,
        string username,
        Objection objection,
        ObjectionResponse? response,
        bool allLeadTypes,
        int? categoryId)
    {
        _clientDb = clientDb;
        _username = username;
        _objection = objection;
        _response = response;
        _allLeadTypes = allLeadTypes;
        _categoryId = categoryId;
        BackgroundColor = Color.FromArgb("#1A1A2E");
        Content = new ScrollView { Content = _content };
        ApplyLocalizedStrings();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (!await WaitForAppearingNavigationAsync()) return;
        _history = await _clientDb.GetObjectionResponseHistoryAsync(
            _objection.Id,
            _response?.Id,
            _username,
            _allLeadTypes,
            _categoryId);
        Render();
    }

    internal override async Task RefreshAfterSyncAsync()
    {
        await base.RefreshAfterSyncAsync();
        _history = await _clientDb.GetObjectionResponseHistoryAsync(
            _objection.Id, _response?.Id, _username, _allLeadTypes, _categoryId);
        Render();
    }

    protected override void ApplyLocalizedStrings() => Render();

    private void Render()
    {
        string responseText = _response?.Text ?? AppStrings.NoResponse;
        Title = AppStrings.ResponseHistoryTitle(responseText);
        _content.Children.Clear();
        if (_history.Count == 0)
        {
            _content.Children.Add(new Label
            {
                Text = AppStrings.NoResponseHistory,
                TextColor = Color.FromArgb("#AAAAAA")
            });
            return;
        }

        var culture = AppStrings.Language == AppLanguage.English
            ? System.Globalization.CultureInfo.GetCultureInfo("en-US")
            : System.Globalization.CultureInfo.GetCultureInfo("he-IL");
        foreach (var history in _history)
        {
            var cardContent = new VerticalStackLayout
            {
                Spacing = 5,
                Children =
                {
                    new Label
                    {
                        Text = history.Outcome == ObjectionOutcomes.Passed
                            ? AppStrings.Worked
                            : AppStrings.DidntWork,
                        TextColor = Colors.White,
                        FontAttributes = FontAttributes.Bold
                    },
                    new Label
                    {
                        Text = AppStrings.ObjectionDetailDate(
                            history.LoggedAt.ToLocalTime().ToString("g", culture)),
                        TextColor = Color.FromArgb("#90CAF9"),
                        FontSize = 12
                    }
                }
            };
            if (!string.IsNullOrEmpty(history.ClientName))
            {
                cardContent.Children.Add(new Label
                {
                    Text = AppStrings.ObjectionDetailLead(AppStrings.PrivacyMode
                        ? AppStrings.Mask(history.ClientName)
                        : history.ClientName),
                    TextColor = Color.FromArgb("#AAAAAA"),
                    FontSize = 12
                });
            }
            _content.Children.Add(new Frame
            {
                BackgroundColor = Color.FromArgb("#24243A"),
                BorderColor = Color.FromArgb("#424242"),
                CornerRadius = 8,
                Padding = new Thickness(12),
                HasShadow = false,
                Content = cardContent
            });
        }
    }
}
