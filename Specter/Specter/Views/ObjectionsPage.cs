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
        tap.Tapped += async (_, _) => await Navigation.PushAsync(
            new ObjectionDetailPage(_clientDb, _username, summary.Objection));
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

    private static Button CreateActionButton(string text) => new()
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
    private readonly VerticalStackLayout _content = new()
    {
        Padding = new Thickness(20),
        Spacing = 14
    };
    private List<PassedObjectionDetail> _passedDetails = new();
    private List<ObjectionLeadTypeCount> _leadTypeCounts = new();

    public ObjectionDetailPage(
        ClientDatabaseService clientDb,
        string username,
        Objection objection)
    {
        _clientDb = clientDb;
        _username = username;
        _objection = objection;
        BackgroundColor = Color.FromArgb("#1A1A2E");
        Content = new ScrollView { Content = _content };
        ApplyLocalizedStrings();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        _passedDetails = await _clientDb.GetPassedObjectionDetailsAsync(
            _objection.Id, _username);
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

        _content.Children.Add(CreateSectionHeading(AppStrings.PassedResponses));
        if (_passedDetails.Count == 0)
        {
            _content.Children.Add(new Label
            {
                Text = AppStrings.NoPassedResponses,
                TextColor = Color.FromArgb("#AAAAAA")
            });
            return;
        }

        var culture = AppStrings.Language == AppLanguage.English
            ? System.Globalization.CultureInfo.GetCultureInfo("en-US")
            : System.Globalization.CultureInfo.GetCultureInfo("he-IL");
        foreach (var detail in _passedDetails)
        {
            var cardContent = new VerticalStackLayout { Spacing = 5 };
            cardContent.Children.Add(new Label
            {
                Text = string.IsNullOrEmpty(detail.Words)
                    ? AppStrings.NoWordsRecorded
                    : detail.Words,
                TextColor = Colors.White,
                FontSize = 15,
                LineBreakMode = LineBreakMode.WordWrap
            });
            cardContent.Children.Add(new Label
            {
                Text = AppStrings.ObjectionDetailDate(
                    detail.LoggedAt.ToLocalTime().ToString("g", culture)),
                TextColor = Color.FromArgb("#90CAF9"),
                FontSize = 12
            });
            if (!string.IsNullOrEmpty(detail.ClientName))
            {
                cardContent.Children.Add(new Label
                {
                    Text = AppStrings.ObjectionDetailLead(AppStrings.PrivacyMode
                        ? AppStrings.Mask(detail.ClientName)
                        : detail.ClientName),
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

    private static Label CreateSectionHeading(string text) => new()
    {
        Text = text,
        FontSize = 19,
        FontAttributes = FontAttributes.Bold,
        TextColor = Color.FromArgb("#1565C0")
    };
}
