using Microsoft.Maui.Layouts;
using Specter.Models;
using Specter.Services;

namespace Specter.Views;

public class ClientsPage : LocalizedContentPage
{
    private readonly AuthService _auth;
    private readonly ClientDatabaseService _clientDb;
    private readonly LeadAgingBucket? _agingBucket;
    private VerticalStackLayout _listLayout = null!;
    private ScrollView _listScroll = null!;
    private LeadBoard _board = null!;
    private LeadBoardViewControls _viewControls = null!;
    private HorizontalStackLayout _filterRow = null!;
    private Entry _searchEntry = null!;
    private Button _addButton = null!;
    private LeadSelectionBar _selectionBar = null!;
    private readonly LeadLabelLegend _legend;
    private readonly LeadFormFlow _leadForm;
    private List<Client> _clients = new();
    private List<ClientCategory> _categories = new();
    private int? _activeCategoryFilter = null; // null means "All"
    private bool _isActionRunning;

    public ClientsPage(
        AuthService auth,
        ClientDatabaseService clientDb,
        LeadAgingBucket? agingBucket = null)
    {
        _auth = auth;
        _clientDb = clientDb;
        _agingBucket = agingBucket;
        _legend = new LeadLabelLegend(_auth.CurrentUsername, ApplyFilter);
        _leadForm = new LeadFormFlow(this, _clientDb, _auth.CurrentUsername, LoadClientsAsync);
        Title = GetPageTitle();
        BackgroundColor = Color.FromArgb("#1A1A2E");
        BuildUI();
    }

    private void BuildUI()
    {
        _searchEntry = new Entry
        {
            Placeholder = AppStrings.SearchPlaceholder,
            BackgroundColor = Color.FromArgb("#2A2A3E"),
            TextColor = Colors.White,
            PlaceholderColor = Color.FromArgb("#888"),
            HorizontalOptions = LayoutOptions.FillAndExpand
        };
        _searchEntry.TextChanged += OnSearchChanged;

        _addButton = new Button
        {
            Text = AppStrings.AddBtn,
            BackgroundColor = Color.FromArgb("#1565C0"),
            TextColor = Colors.White,
            WidthRequest = 80,
            HeightRequest = 48
        };
        _addButton.Clicked += async (_, _) => await OnAddClientAsync();

        _selectionBar = new LeadSelectionBar(
            ApplyFilter,
            selected => BulkArchivePage.RunAsync(Navigation, _clientDb, selected),
            selected => BulkPostponePage.RunAsync(Navigation, _clientDb, selected),
            LoadClientsAsync);

        _viewControls = new LeadBoardViewControls("clients");
        _viewControls.Changed += ApplyFilter;

        var topRow = new HorizontalStackLayout
        {
            Spacing = 12,
            Children =
            {
                _searchEntry,
                _addButton
            }
        };

        _listLayout = new VerticalStackLayout { Spacing = 8 };

        _filterRow = new HorizontalStackLayout { Spacing = 8 };

        var filterScroll = new ScrollView
        {
            Orientation = ScrollOrientation.Horizontal,
            Content = _filterRow,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Never
        };

        _listScroll = new ScrollView
        {
            Content = _listLayout,
            VerticalOptions = LayoutOptions.Fill
        };
        _board = new LeadBoard { IsVisible = false };

        var contentViews = new Grid();
        contentViews.Add(_listScroll);
        contentViews.Add(_board);

        Content = new Grid
        {
            Padding = new Thickness(16),
            RowDefinitions =
            {
                new RowDefinition { Height = GridLength.Auto },
                new RowDefinition { Height = GridLength.Auto },
                new RowDefinition { Height = GridLength.Auto },
                new RowDefinition { Height = GridLength.Auto },
                new RowDefinition { Height = GridLength.Auto },
                new RowDefinition { Height = GridLength.Star }
            },
            Children =
            {
                _selectionBar,
                topRow,
                filterScroll,
                _viewControls,
                _legend,
                contentViews
            }
        };

        Grid.SetRow(_selectionBar, 0);
        Grid.SetRow(topRow, 1);
        Grid.SetRow(filterScroll, 2);
        Grid.SetRow(_viewControls, 3);
        Grid.SetRow(_legend, 4);
        Grid.SetRow(contentViews, 5);
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (!await WaitForAppearingNavigationAsync()) return;
        await LoadClientsAsync();
    }

    internal override async Task RefreshAfterSyncAsync()
    {
        await base.RefreshAfterSyncAsync();
        await LoadClientsAsync();
    }

    private async Task LoadClientsAsync()
    {
        _selectionBar.ClearSelection(renderCards: false);
        _clients = await _clientDb.GetClientsAsync(_auth.CurrentUsername);
        if (_agingBucket.HasValue)
        {
            _clients = _clients
                .Where(client => ClientDatabaseService.GetLeadAging(client).Bucket ==
                    _agingBucket.Value)
                .ToList();
        }
        _categories = await _clientDb.GetCategoriesAsync(_auth.CurrentUsername);
        RebuildFilterChips();
        ApplyFilter();
    }

    private void OnSearchChanged(object? sender, TextChangedEventArgs e)
    {
        ApplyFilter();
    }

    private void RebuildFilterChips()
    {
        _filterRow.Children.Clear();

        // "All" chip
        var allChip = MakeFilterChip(AppStrings.AllCategories, null);
        _filterRow.Children.Add(allChip);

        foreach (var cat in _categories)
            _filterRow.Children.Add(MakeFilterChip(cat.Name, cat.Id));
    }

    private Button MakeFilterChip(string label, int? categoryId)
    {
        bool isActive = _activeCategoryFilter == categoryId;
        var chip = new Button
        {
            Text = label,
            FontSize = 12,
            HeightRequest = 30,
            Padding = new Thickness(10, 0),
            CornerRadius = 15,
            BackgroundColor = isActive ? Color.FromArgb("#1565C0") : Color.FromArgb("#2A2A3E"),
            TextColor = Colors.White
        };
        chip.Clicked += (_, _) =>
        {
            _activeCategoryFilter = categoryId;
            RebuildFilterChips();
            ApplyFilter();
        };
        return chip;
    }

    private void ApplyFilter()
    {
        string query = _searchEntry.Text?.Trim() ?? "";
        var filtered = query.Length == 0
            ? _clients
            : _clients.Where(client =>
                client.Name.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                client.PhoneNumber.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                client.ClientNumber.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                client.Notes.Contains(query, StringComparison.OrdinalIgnoreCase))
                .ToList();
        if (_activeCategoryFilter.HasValue)
            filtered = filtered
                .Where(client => client.CategoryId == _activeCategoryFilter)
                .ToList();
        _legend.SetClients(filtered);
        RenderList(filtered.Where(LeadLabelFilter.Matches).ToList());
    }

    private void RenderList(List<Client> clients)
    {
        _selectionBar.SetCandidates(clients);
        bool boardView = _viewControls.ViewMode == LeadListViewMode.Board;
        _listScroll.IsVisible = !boardView;
        _board.IsVisible = boardView;
        if (boardView)
        {
            _board.Render(
                clients,
                _categories,
                _viewControls.GroupingMode,
                BuildBoardCard);
            return;
        }

        _listLayout.Children.Clear();
        if (clients.Count == 0)
        {
            _listLayout.Children.Add(new Label
            {
                Text = AppStrings.NoClients,
                TextColor = Color.FromArgb("#888"),
                HorizontalOptions = LayoutOptions.Center
            });
            return;
        }

        string? lastDate = null;
        foreach (var client in clients)
        {
            string dateStr = client.CreatedAt.ToLocalTime().ToString("dd/MM/yyyy");
            if (dateStr != lastDate)
            {
                lastDate = dateStr;
                _listLayout.Children.Add(AppLayout.KeepLeftToRight(new Label
                {
                    Text = dateStr,
                    TextColor = Color.FromArgb("#888"),
                    FontSize = 12,
                    FontAttributes = FontAttributes.Bold,
                    Margin = new Thickness(0, 8, 0, 2),
                    HorizontalOptions = LayoutOptions.Start
                }));
            }
            _listLayout.Children.Add(BuildClientCard(client));
        }
    }

    private View BuildBoardCard(Client client)
    {
        var card = new LeadBoardCard(client,
        [
            CreateBoardCategoryButton(client),
            CreateBoardActionButton(
                AppStrings.LookoutAction,
                "#90CAF9",
                async () =>
                {
                    if (await LookoutFlow.RunAsync(this, _clientDb, client))
                        await LoadClientsAsync();
                }),
            CreateBoardActionButton(
                AppStrings.Archive,
                "#AAAAAA",
                async () =>
                {
                    if (await ArchiveFlow.RunAsync(this, _clientDb, client))
                        await LoadClientsAsync();
                }),
            CreateBoardActionButton(
                AppStrings.Edit,
                "#FFFFFF",
                () => OnEditClientAsync(client))
        ], LoadClientsAsync);
        _selectionBar.ConfigureCard(card, client);
        return card;
    }

    private Button CreateBoardCategoryButton(Client client)
    {
        string label = client.CategoryId.HasValue
            ? (_categories.FirstOrDefault(category => category.Id == client.CategoryId)?.Name
                ?? AppStrings.CategoryLabel)
            : AppStrings.CategoryLabel;
        var button = CreateBoardButton(label, "#FFD54F");
        button.BorderColor = Color.FromArgb("#FFD54F");
        button.BorderWidth = 1;
        button.Clicked += async (_, _) => await AssignCategoryAsync(client);
        return button;
    }

    private Button CreateBoardActionButton(
        string text,
        string textColor,
        Func<Task> action)
    {
        var button = CreateBoardButton(text, textColor);
        button.Clicked += async (_, _) =>
        {
            if (_isActionRunning) return;
            _isActionRunning = true;
            try
            {
                await action();
            }
            finally
            {
                _isActionRunning = false;
            }
        };
        return button;
    }

    private static Button CreateBoardButton(string text, string textColor) => new()
    {
        Text = text,
        FontSize = 10,
        HeightRequest = 28,
        Padding = new Thickness(7, 0),
        BackgroundColor = Color.FromArgb("#424242"),
        TextColor = Color.FromArgb(textColor),
        CornerRadius = 6
    };

    private async Task AssignCategoryAsync(Client client)
    {
        var categoryOptions = _categories.Select(category => category.Name).ToArray();
        var allOptions = categoryOptions
            .Concat([AppStrings.AddCategory, AppStrings.NoCategoryOption])
            .ToArray();
        string? chosen = await DisplayActionSheet(
            AppStrings.CategoryLabel,
            AppStrings.Cancel,
            null,
            allOptions);
        if (chosen == null || chosen == AppStrings.Cancel) return;

        if (chosen == AppStrings.AddCategory)
        {
            var created = await CategoryCreationFlow.RunAsync(
                this, _clientDb, _auth.CurrentUsername);
            if (created == null) return;
            _categories.Add(created);
            client.CategoryId = created.Id;
        }
        else if (chosen == AppStrings.NoCategoryOption)
        {
            client.CategoryId = null;
        }
        else
        {
            client.CategoryId = _categories
                .FirstOrDefault(category => category.Name == chosen)?.Id;
        }

        await _clientDb.SaveClientAsync(client);
        await LoadClientsAsync();
    }

    private View BuildClientCard(Client client)
    {
        var details = new VerticalStackLayout { Spacing = 6 };
        details.Children.Add(new Label
        {
            Text = AppStrings.CallAttempts(client.CallAttemptCount),
            TextColor = Color.FromArgb("#90CAF9"),
            FontSize = 13
        });
        details.Children.Add(new HorizontalStackLayout
        {
            Spacing = 8,
            Children =
            {
                new Label
                {
                    Text = AppStrings.PrivacyMode ? AppStrings.Mask(client.Name) : client.Name,
                    TextColor = Colors.White,
                    FontSize = 15,
                    FontAttributes = FontAttributes.Bold,
                    HorizontalOptions = LayoutOptions.FillAndExpand
                },
                AppLayout.KeepLeftToRight(new Label
                {
                    Text = $"#{client.ClientNumber}",
                    TextColor = Color.FromArgb("#888"),
                    FontSize = 12
                })
            }
        });

        if (client.CategoryId.HasValue)
        {
            var cat = _categories.FirstOrDefault(c => c.Id == client.CategoryId.Value);
            if (cat != null)
            {
                details.Children.Add(new Label
                {
                    Text = $" {cat.Name}",
                    TextColor = Color.FromArgb("#FFD54F"),
                    FontSize = 12
                });
            }
        }

        if (!string.IsNullOrEmpty(client.PhoneNumber))
        {
            details.Children.Add(AppLayout.KeepLeftToRight(new Label
            {
                Text = AppStrings.PrivacyMode ? AppStrings.Mask(client.PhoneNumber) : client.PhoneNumber,
                TextColor = Color.FromArgb("#90CAF9"),
                FontSize = 13
            }));
        }

        if (!string.IsNullOrEmpty(client.Notes))
        {
            details.Children.Add(new Label
            {
                Text = client.Notes,
                TextColor = Color.FromArgb("#CCC"),
                FontSize = 12,
                MaxLines = 2,
                LineBreakMode = LineBreakMode.TailTruncation
            });
        }

        LeadAging aging = ClientDatabaseService.GetLeadAging(client);
        if (aging.DaysSinceCall is int daysSince)
        {
            details.Children.Add(new Label
            {
                Text = AppStrings.DaysSinceCalledLabel(daysSince),
                TextColor = aging.Bucket switch
                {
                    LeadAgingBucket.Today => Color.FromArgb("#4CAF50"),
                    LeadAgingBucket.OneDay => Color.FromArgb("#FFD54F"),
                    LeadAgingBucket.TwoToThreeDays => Color.FromArgb("#FF7043"),
                    _ => Color.FromArgb("#888")
                },
                FontSize = 12
            });
        }
        details.Children.Add(new AutoArchiveNote(client));
        details.Children.Add(new MustCallControl(client, LoadClientsAsync));
        details.Children.Add(new LeadLabelControl(client, LoadClientsAsync));

        var frame = new Frame
        {
            BackgroundColor = Color.FromArgb("#2A2A3E"),
            CornerRadius = 10,
            Padding = new Thickness(12),
            Content = details
        };

        var archiveBtn = new Button
        {
            Text = AppStrings.Archive,
            FontSize = 11,
            HeightRequest = 28,
            BackgroundColor = Color.FromArgb("#424242"),
            TextColor = Color.FromArgb("#AAAAAA"),
            CornerRadius = 6,
            HorizontalOptions = LayoutOptions.End
        };
        archiveBtn.Clicked += async (_, _) =>
        {
            if (_isActionRunning) return;
            _isActionRunning = true;
            try
            {
                if (!await ArchiveFlow.RunAsync(this, _clientDb, client)) return;
                await LoadClientsAsync();
            }
            finally
            {
                _isActionRunning = false;
            }
        };
        var lookoutBtn = new Button
        {
            Text = AppStrings.LookoutAction,
            FontSize = 11,
            HeightRequest = 28,
            BackgroundColor = Color.FromArgb("#424242"),
            TextColor = Color.FromArgb("#90CAF9"),
            CornerRadius = 6,
            HorizontalOptions = LayoutOptions.End
        };
        lookoutBtn.Clicked += async (_, _) =>
        {
            if (_isActionRunning) return;
            _isActionRunning = true;
            try
            {
                if (!await LookoutFlow.RunAsync(this, _clientDb, client)) return;
                await LoadClientsAsync();
            }
            finally
            {
                _isActionRunning = false;
            }
        };
        // Category quick-assign button
        var catLabel = client.CategoryId.HasValue
            ? (_categories.FirstOrDefault(c => c.Id == client.CategoryId.Value)?.Name ?? AppStrings.CategoryLabel)
            : AppStrings.CategoryLabel;

        var categoryBtn = new Button
        {
            Text = $" {catLabel}",
            FontSize = 11,
            HeightRequest = 28,
            BackgroundColor = Color.FromArgb("#2A2A3E"),
            TextColor = Color.FromArgb("#FFD54F"),
            CornerRadius = 6,
            HorizontalOptions = LayoutOptions.Start,
            BorderColor = Color.FromArgb("#FFD54F"),
            BorderWidth = 1
        };
        categoryBtn.Clicked += async (_, _) =>
        {
            // Build action sheet options: existing categories + Add New + Remove Category
            var catOptions = _categories.Select(c => c.Name).ToArray();
            var extras = new[] { AppStrings.AddCategory, AppStrings.NoCategoryOption };
            var all = catOptions.Concat(extras).ToArray();

            string? chosen = await DisplayActionSheet(AppStrings.CategoryLabel, AppStrings.Cancel, null, all);
            if (chosen == null || chosen == AppStrings.Cancel) return;

            if (chosen == AppStrings.AddCategory)
            {
                var created = await CategoryCreationFlow.RunAsync(
                    this, _clientDb, _auth.CurrentUsername);
                if (created == null) return;
                _categories.Add(created);
                client.CategoryId = created.Id;
            }
            else if (chosen == AppStrings.NoCategoryOption)
            {
                client.CategoryId = null;
            }
            else
            {
                var selected = _categories.FirstOrDefault(c => c.Name == chosen);
                if (selected != null) client.CategoryId = selected.Id;
            }

            await _clientDb.SaveClientAsync(client);
            await LoadClientsAsync();
        };

        var editBtn = new Button
        {
            Text = AppStrings.Edit,
            FontSize = 11,
            HeightRequest = 28,
            BackgroundColor = Color.FromArgb("#424242"),
            TextColor = Colors.White,
            CornerRadius = 6,
            HorizontalOptions = LayoutOptions.End
        };
        editBtn.Clicked += async (_, _) => await OnEditClientAsync(client);

        details.Children.Add(new FlexLayout
        {
            Direction = FlexDirection.Row,
            Wrap = FlexWrap.Wrap,
            JustifyContent = FlexJustify.End,
            AlignItems = FlexAlignItems.Center,
            Children = { categoryBtn, lookoutBtn, archiveBtn, editBtn }
        });
        if (client.IsArchived && AppStrings.IsSoldArchiveOutcome(client.ArchiveOutcome))
        {
            var editConductsBtn = new Button
            {
                Text = AppStrings.SaleConductsEdit,
                FontSize = 11,
                HeightRequest = 28,
                BackgroundColor = Color.FromArgb("#2A2A3E"),
                TextColor = Color.FromArgb("#4CAF50"),
                CornerRadius = 6,
                HorizontalOptions = LayoutOptions.End
            };
            editConductsBtn.Clicked += async (_, _) =>
            {
                var sales = new SalesService(_clientDb);
                var existing = await sales.GetArchivedAsync(client.Username, client.Id);
                var prompt = new ConductsPromptPage(_clientDb, client.Username,
                    conductIds: existing?.ConductIds, showTypes: false);
                await DiagnosticNavigation.PushAsync(Navigation, prompt);
                var selection = await prompt.WaitForResultAsync();
                if (selection != null)
                    await sales.SetArchivedConductsAsync(client, selection.ConductIds);
            };
            details.Children.Add(editConductsBtn);
        }
        _selectionBar.ConfigureCard(frame, client);
        return frame;
    }

    private async Task OnAddClientAsync()
    {
        await _leadForm.ShowAsync(null);
    }

    private async Task OnEditClientAsync(Client client)
    {
        await _leadForm.ShowAsync(client);
    }

    protected override void ApplyLocalizedStrings()
    {
        Title = GetPageTitle();
        _searchEntry.Placeholder = AppStrings.SearchPlaceholder;
        _addButton.Text = AppStrings.AddBtn;
        _selectionBar.ApplyLocalizedStrings();
        _viewControls.ApplyLocalizedStrings();
        RebuildFilterChips();
        ApplyFilter();
    }

    private string GetPageTitle() => _agingBucket.HasValue
        ? AppStrings.LeadAgingBucketTitle(_agingBucket.Value)
        : AppStrings.ClientsTitle;
}
