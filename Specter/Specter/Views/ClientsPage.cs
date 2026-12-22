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
    private List<Client> _clients = new();
    private List<ClientCategory> _categories = new();
    private int? _activeCategoryFilter = null; // null means "All"
    private bool _isOpeningForm;
    private bool _isLoggingAttempt;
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
        await ShowClientFormAsync(null);
    }

    private async Task OnEditClientAsync(Client client)
    {
        await ShowClientFormAsync(client);
    }

    private async Task ShowClientFormAsync(Client? existing)
    {
        if (_isOpeningForm) return;
        _isOpeningForm = true;
        try
        {
        bool isNew = existing == null;
        var client = existing ?? new Client
        {
            Username = _auth.CurrentUsername,
            AutoArchiveEnabled = LeadAutoArchiveService.GetPreference().EnabledForNewLeads
        };

        var categories = await _clientDb.GetCategoriesAsync(_auth.CurrentUsername);
        var labels = await new LeadLabelService(_clientDb).GetAsync(_auth.CurrentUsername);
        var leadLabelTitle = new Label { Text = AppStrings.SetLabel, TextColor = Colors.White };
        var leadLabelPicker = new Picker { BackgroundColor = Color.FromArgb("#2A2A3E"),
            TextColor = Colors.White };
        leadLabelPicker.Items.Add(AppStrings.NoLabel);
        foreach (var label in labels) leadLabelPicker.Items.Add(label.Name);
        leadLabelPicker.Items.Add(AppStrings.NewLabelOption);
        leadLabelPicker.SelectedIndex = Math.Max(0, labels.FindIndex(label => label.Id == client.LabelId) + 1);
        var noLabelsMessage = new Label { Text = AppStrings.NoLabels,
            TextColor = Color.FromArgb("#AAAAAA"), IsVisible = labels.Count == 0 };

        var titleEntry = new Entry
        {
            Text = client.Title ?? "",
            Placeholder = AppStrings.TitlePlaceholder,
            BackgroundColor = Color.FromArgb("#2A2A3E"),
            TextColor = Colors.White,
            PlaceholderColor = Color.FromArgb("#888")
        };

        var nameEntry = new Entry
        {
            Text = client.Name,
            Placeholder = AppStrings.NamePlaceholder,
            BackgroundColor = Color.FromArgb("#2A2A3E"),
            TextColor = Colors.White,
            PlaceholderColor = Color.FromArgb("#888")
        };

        var phoneEntry = AppLayout.KeepLeftToRight(new Entry
        {
            Text = client.PhoneNumber,
            Placeholder = AppStrings.PhonePlaceholder,
            Keyboard = Keyboard.Telephone,
            BackgroundColor = Color.FromArgb("#2A2A3E"),
            TextColor = Colors.White,
            PlaceholderColor = Color.FromArgb("#888")
        });

        var clientNumEntry = AppLayout.KeepLeftToRight(new Entry
        {
            Text = client.ClientNumber,
            Placeholder = AppStrings.ClientNumPlaceholder,
            BackgroundColor = Color.FromArgb("#2A2A3E"),
            TextColor = Colors.White,
            PlaceholderColor = Color.FromArgb("#888")
        });

        // Category label
        var categoryLabel = new Label
        {
            Text = AppStrings.CategoryLabel,
            TextColor = Color.FromArgb("#AAAAAA"),
            FontSize = 13
        };

        // Picker — first item is always "— No Category —"
        var categoryPicker = new Picker
        {
            BackgroundColor = Color.FromArgb("#2A2A3E"),
            TextColor = Colors.White,
            TitleColor = Color.FromArgb("#888")
        };
        categoryPicker.Items.Add(AppStrings.NoCategoryOption);
        foreach (var cat in categories)
            categoryPicker.Items.Add(cat.Name);
        // Select current category if editing
        if (client.CategoryId.HasValue)
        {
            var idx = categories.FindIndex(c => c.Id == client.CategoryId.Value);
            categoryPicker.SelectedIndex = idx >= 0 ? idx + 1 : 0;
        }
        else
        {
            categoryPicker.SelectedIndex = 0;
        }

        // "Add category" button
        var addCategoryBtn = new Button
        {
            Text = AppStrings.AddCategory,
            FontSize = 11,
            HeightRequest = 30,
            BackgroundColor = Color.FromArgb("#2A2A3E"),
            TextColor = Color.FromArgb("#90CAF9"),
            HorizontalOptions = LayoutOptions.Start
        };
        addCategoryBtn.Clicked += async (_, _) =>
        {
            var created = await CategoryCreationFlow.RunAsync(
                this, _clientDb, _auth.CurrentUsername);
            if (created == null) return;
            categories.Add(created);
            categoryPicker.Items.Add(created.Name);
            categoryPicker.SelectedIndex = categoryPicker.Items.Count - 1;
        };

        var notesEditor = new Editor
        {
            Text = client.Notes,
            Placeholder = AppStrings.NotesPlaceholder,
            BackgroundColor = Color.FromArgb("#2A2A3E"),
            TextColor = Colors.White,
            PlaceholderColor = Color.FromArgb("#888"),
            HeightRequest = 100,
            AutoSize = EditorAutoSizeOption.Disabled
        };

        var copyTitleToNotesBtn = new Button
        {
            Text = AppStrings.CopyTitleToNotes,
            FontSize = 12,
            HeightRequest = 30,
            BackgroundColor = Color.FromArgb("#2A2A3E"),
            TextColor = Color.FromArgb("#90CAF9"),
            HorizontalOptions = LayoutOptions.Fill
        };
        copyTitleToNotesBtn.Clicked += (_, _) =>
        {
            if (!string.IsNullOrWhiteSpace(titleEntry.Text))
                notesEditor.Text = titleEntry.Text;
        };

        var closingLabel = new Label
        {
            Text = AppStrings.ClosingChanceLabel,
            TextColor = Color.FromArgb("#AAAAAA"),
            FontSize = 13
        };
        var closingEntry = AppLayout.KeepLeftToRight(new Entry
        {
            Text = client.ClosingChance.ToString(),
            Placeholder = "0-100",
            Keyboard = Keyboard.Numeric,
            BackgroundColor = Color.FromArgb("#2A2A3E"),
            TextColor = Colors.White,
            PlaceholderColor = Color.FromArgb("#888")
        });

        var autoArchiveLabel = new Label
        {
            Text = AppStrings.AutoArchiveIfNotCalled,
            TextColor = Color.FromArgb("#AAAAAA"),
            VerticalTextAlignment = TextAlignment.Center
        };
        var autoArchiveSwitch = new Switch { IsToggled = client.AutoArchiveEnabled };
        var mustCallLabel = new Label { Text = AppStrings.MustCallTitle, TextColor = Colors.White,
            VerticalTextAlignment = TextAlignment.Center };
        var mustCallCheck = new CheckBox { IsChecked = client.IsMustCall };
        var autoArchiveDaysLabel = new Label
        {
            Text = AppStrings.AutoArchiveDaysOptional,
            TextColor = Color.FromArgb("#AAAAAA"),
            FontSize = 13
        };
        var autoArchiveDaysEntry = AppLayout.KeepLeftToRight(new Entry
        {
            Text = client.AutoArchiveDays?.ToString() ?? "",
            Placeholder = AppStrings.AutoArchiveDefaultPlaceholder(
                LeadAutoArchiveService.GetPreference().DefaultDays),
            PlaceholderColor = Color.FromArgb("#AAAAAA"),
            Keyboard = Keyboard.Numeric,
            BackgroundColor = Color.FromArgb("#2A2A3E"),
            TextColor = Colors.White
        });
        var autoArchiveEffectiveLabel = new Label
        {
            TextColor = Color.FromArgb("#90CAF9"),
            FontSize = 12
        };
        void UpdateAutoArchivePreview()
        {
            var preference = LeadAutoArchiveService.GetPreference();
            autoArchiveDaysEntry.Placeholder = AppStrings.AutoArchiveDefaultPlaceholder(
                preference.DefaultDays);
            int? overrideDays = int.TryParse(autoArchiveDaysEntry.Text?.Trim(), out int enteredDays) &&
                enteredDays >= 0 ? enteredDays : null;
            autoArchiveEffectiveLabel.Text = AppStrings.AutoArchiveEffectiveDays(
                LeadAutoArchiveService.GetDays(overrideDays, preference));
            autoArchiveEffectiveLabel.IsVisible = autoArchiveSwitch.IsToggled;
        }
        autoArchiveSwitch.Toggled += (_, _) => UpdateAutoArchivePreview();
        autoArchiveDaysEntry.TextChanged += (_, _) => UpdateAutoArchivePreview();
        UpdateAutoArchivePreview();

        var scheduledDateLabel = new Label
        {
            Text = AppStrings.ScheduledDate,
            TextColor = Color.FromArgb("#AAAAAA"),
            FontSize = 13
        };

        var scheduledDatePicker = AppLayout.KeepLeftToRight(new DatePicker
        {
            Format = "dd/MM/yyyy",
            BackgroundColor = Color.FromArgb("#2A2A3E"),
            TextColor = Colors.White,
            MinimumDate = DateTime.Today
        });
        if (client.ScheduledDate.HasValue)
            scheduledDatePicker.Date = client.ScheduledDate.Value;
        else
            scheduledDatePicker.Date = DateTime.Today;

        var dateOffsetRow = new HorizontalStackLayout { Spacing = 8 };
        var offsets = new[] { (AppStrings.Today, 0), ("+1", 1), ("+2", 2), ("+3", 3), ("+7", 7), ("+14", 14), ("+30", 30) };
        var dateOffsetButtons = new List<Button>();
        foreach (var (label, days) in offsets)
        {
            var btn = new Button
            {
                Text = days == 0 ? label : AppLayout.FixedText(label),
                FontSize = 12,
                HeightRequest = 32,
                Padding = new Thickness(8, 0),
                BackgroundColor = Color.FromArgb("#2A2A3E"),
                TextColor = Colors.White,
                CornerRadius = 6,
                BorderColor = Color.FromArgb("#555"),
                BorderWidth = 1
            };
            int d = days;
            btn.Clicked += (_, _) => scheduledDatePicker.Date = DateTime.Today.AddDays(d);
            dateOffsetButtons.Add(btn);
            dateOffsetRow.Children.Add(btn);
        }

        var dateOffsetScroll = new ScrollView
        {
            Orientation = ScrollOrientation.Horizontal,
            Content = dateOffsetRow,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Never
        };

        var saveBtn = new Button
        {
            Text = isNew ? AppStrings.AddClientTitle : AppStrings.Save,
            BackgroundColor = Color.FromArgb("#1565C0"),
            TextColor = Colors.White,
            CornerRadius = 8
        };

        var layout = new VerticalStackLayout
        {
            Spacing = 12,
            Padding = new Thickness(0),
            Children =
            {
                titleEntry,
                nameEntry,
                clientNumEntry,
                phoneEntry,
                categoryLabel,
                categoryPicker,
                leadLabelTitle,
                noLabelsMessage,
                leadLabelPicker,
                addCategoryBtn,
                copyTitleToNotesBtn,
                notesEditor,
                closingLabel,
                closingEntry,
                new HorizontalStackLayout { Spacing = 8, Children = { mustCallCheck, mustCallLabel } },
                new HorizontalStackLayout
                {
                    Spacing = 8,
                    Children = { autoArchiveLabel, autoArchiveSwitch }
                },
                autoArchiveEffectiveLabel,
                autoArchiveDaysLabel,
                autoArchiveDaysEntry,
                scheduledDateLabel,
                dateOffsetScroll,
                scheduledDatePicker,
                saveBtn
            }
        };

        Label? attemptLabel = null;
        Button? logAttemptBtn = null;
        Button? deleteBtn = null;
        if (!isNew)
        {
            attemptLabel = new Label
            {
                Text = AppStrings.CallAttempts(client.CallAttemptCount),
                TextColor = Color.FromArgb("#90CAF9"),
                FontSize = 16,
                FontAttributes = FontAttributes.Bold
            };
            logAttemptBtn = new Button
            {
                Text = AppStrings.LogCallBtn,
                BackgroundColor = Color.FromArgb("#1565C0"),
                TextColor = Colors.White,
                CornerRadius = 8
            };
            layout.Children.Insert(0, attemptLabel);
            layout.Children.Insert(1, logAttemptBtn);
            logAttemptBtn.Clicked += async (_, _) =>
            {
                if (_isLoggingAttempt) return;
                _isLoggingAttempt = true;
                logAttemptBtn.IsEnabled = false;
                saveBtn.IsEnabled = false;
                try
                {
                    client.CallAttemptCount = await _clientDb.LogCallAttemptAsync(client.Id, client.Username);
                    attemptLabel.Text = AppStrings.CallAttempts(client.CallAttemptCount);
                    await LoadClientsAsync();
                }
                catch (Exception ex)
                {
                    await DisplayAlert(AppStrings.Error, AppStrings.CouldNotLogCall(ex.Message), AppStrings.Ok);
                }
                finally
                {
                    logAttemptBtn.IsEnabled = true;
                    saveBtn.IsEnabled = true;
                    _isLoggingAttempt = false;
                }
            };

            deleteBtn = new Button
            {
                Text = AppStrings.DeleteClient,
                BackgroundColor = Color.FromArgb("#B71C1C"),
                TextColor = Colors.White,
                CornerRadius = 8
            };
            layout.Children.Add(deleteBtn);
            deleteBtn.Clicked += async (_, _) =>
            {
                bool confirm = await DisplayAlert(
                    AppStrings.Delete,
                    AppStrings.DeleteMsg(client.Name),
                    AppStrings.Delete,
                    AppStrings.Cancel);
                if (!confirm) return;

                await _clientDb.DeleteClientAsync(client.Id);
                await DiagnosticNavigation.PopAsync(Navigation);
                await LoadClientsAsync();
            };
        }

        var formPage = new ClientFormPage
        {
            Title = isNew ? AppStrings.AddClientTitle : AppStrings.EditClientTitle,
            BackgroundColor = Color.FromArgb("#1A1A2E"),
            Content = new ScrollView
            {
                Content = new StackLayout
                {
                    Padding = new Thickness(16),
                    Spacing = 12,
                    Children = { layout }
                }
            }
        };
        int lastSelectedLabelIndex = leadLabelPicker.SelectedIndex;
        bool handlingLabelChoice = false;
        leadLabelPicker.SelectedIndexChanged += async (_, _) =>
        {
            if (handlingLabelChoice) return;
            if (leadLabelPicker.SelectedIndex != labels.Count + 1)
            {
                lastSelectedLabelIndex = leadLabelPicker.SelectedIndex;
                return;
            }
            handlingLabelChoice = true;
            saveBtn.IsEnabled = false;
            leadLabelPicker.IsEnabled = false;
            try
            {
                var created = await LeadLabelFlow.CreateAsync(formPage,
                    new LeadLabelService(_clientDb), new StylePresetService(_clientDb), client.Username);
                if (created == null)
                {
                    leadLabelPicker.SelectedIndex = lastSelectedLabelIndex;
                    return;
                }
                labels.Add(created);
                leadLabelPicker.Items.Insert(labels.Count, created.Name);
                noLabelsMessage.IsVisible = false;
                lastSelectedLabelIndex = labels.Count;
                leadLabelPicker.SelectedIndex = lastSelectedLabelIndex;
            }
            finally
            {
                leadLabelPicker.IsEnabled = true;
                saveBtn.IsEnabled = true;
                handlingLabelChoice = false;
            }
        };
        formPage.Localize = () =>
        {
            formPage.Title = isNew ? AppStrings.AddClientTitle : AppStrings.EditClientTitle;
            titleEntry.Placeholder = AppStrings.TitlePlaceholder;
            nameEntry.Placeholder = AppStrings.NamePlaceholder;
            phoneEntry.Placeholder = AppStrings.PhonePlaceholder;
            clientNumEntry.Placeholder = AppStrings.ClientNumPlaceholder;
            categoryLabel.Text = AppStrings.CategoryLabel;
            leadLabelTitle.Text = AppStrings.SetLabel;
            leadLabelPicker.Items[0] = AppStrings.NoLabel;
            leadLabelPicker.Items[^1] = AppStrings.NewLabelOption;
            noLabelsMessage.Text = AppStrings.NoLabels;
            if (categoryPicker.Items.Count > 0)
                categoryPicker.Items[0] = AppStrings.NoCategoryOption;
            addCategoryBtn.Text = AppStrings.AddCategory;
            notesEditor.Placeholder = AppStrings.NotesPlaceholder;
            copyTitleToNotesBtn.Text = AppStrings.CopyTitleToNotes;
            closingLabel.Text = AppStrings.ClosingChanceLabel;
            autoArchiveLabel.Text = AppStrings.AutoArchiveIfNotCalled;
            mustCallLabel.Text = AppStrings.MustCallTitle;
            autoArchiveDaysLabel.Text = AppStrings.AutoArchiveDaysOptional;
            UpdateAutoArchivePreview();
            scheduledDateLabel.Text = AppStrings.ScheduledDate;
            dateOffsetButtons[0].Text = AppStrings.Today;
            saveBtn.Text = isNew ? AppStrings.AddClientTitle : AppStrings.Save;
            if (attemptLabel != null)
                attemptLabel.Text = AppStrings.CallAttempts(client.CallAttemptCount);
            if (logAttemptBtn != null)
                logAttemptBtn.Text = AppStrings.LogCallBtn;
            if (deleteBtn != null)
                deleteBtn.Text = AppStrings.DeleteClient;
        };

        saveBtn.Clicked += async (_, _) =>
        {
            client.Name = nameEntry.Text?.Trim() ?? "";
            client.PhoneNumber = phoneEntry.Text?.Trim() ?? "";
            client.ClientNumber = clientNumEntry.Text?.Trim() ?? "";
            client.Notes = notesEditor.Text?.Trim() ?? "";

            if (string.IsNullOrWhiteSpace(client.Name))
            {
                await DisplayAlert(AppStrings.Error, AppStrings.NameRequired, AppStrings.Ok);
                return;
            }

            if (string.IsNullOrWhiteSpace(notesEditor.Text))
            {
                await DisplayAlert(AppStrings.Error, AppStrings.NotesRequired, AppStrings.Ok);
                return;
            }

            bool hasPhone = !string.IsNullOrWhiteSpace(client.PhoneNumber);
            bool hasClientNum = !string.IsNullOrWhiteSpace(client.ClientNumber);

            if (hasPhone && client.PhoneNumber.Length != 10)
            {
                await DisplayAlert(AppStrings.Error, AppStrings.PhoneLengthError, AppStrings.Ok);
                return;
            }
            if (isNew)
            {
                // Only verify if exactly one is filled
                if (hasPhone && !hasClientNum)
                {
                    string confirm = await DisplayPromptAsync(AppStrings.ConfirmPhone,
                        AppStrings.ConfirmPhoneMsg, AppStrings.Ok, AppStrings.Cancel,
                        keyboard: Keyboard.Telephone);
                    if (confirm == null) return;
                    if ((confirm?.Trim() ?? "") != client.PhoneNumber)
                    {
                        await DisplayAlert(AppStrings.Mismatch, AppStrings.PhoneMismatchMsg, AppStrings.Ok);
                        return;
                    }
                }

                if (hasClientNum && !hasPhone)
                {
                    string confirmNum = await DisplayPromptAsync(AppStrings.ConfirmClientNum,
                        AppStrings.ConfirmClientNumMsg, AppStrings.Ok, AppStrings.Cancel,
                        keyboard: Keyboard.Numeric);
                    if (confirmNum == null) return;
                    if ((confirmNum?.Trim() ?? "") != client.ClientNumber)
                    {
                        await DisplayAlert(AppStrings.Mismatch, AppStrings.ClientNumMismatchMsg, AppStrings.Ok);
                        return;
                    }
                }
            }

            client.ScheduledDate = scheduledDatePicker.Date;
            client.Title = titleEntry.Text?.Trim() ?? "";
            if (int.TryParse(closingEntry.Text?.Trim(), out int chance) && chance >= 0 && chance <= 100)
                client.ClosingChance = chance;
            else if (!string.IsNullOrWhiteSpace(closingEntry.Text))
            {
                await DisplayAlert(AppStrings.Error, AppStrings.ClosingChanceError, AppStrings.Ok);
                return;
            }
            int pickerIdx = categoryPicker.SelectedIndex;
            int? autoArchiveDays = null;
            if (!string.IsNullOrWhiteSpace(autoArchiveDaysEntry.Text))
            {
                if (!int.TryParse(autoArchiveDaysEntry.Text.Trim(), out int parsedDays) || parsedDays < 0)
                {
                    await DisplayAlert(AppStrings.Error, AppStrings.AutoArchiveDaysError, AppStrings.Ok);
                    return;
                }
                autoArchiveDays = parsedDays;
            }
            client.AutoArchiveEnabled = autoArchiveSwitch.IsToggled;
            bool mustCallChanged = client.IsMustCall != mustCallCheck.IsChecked;
            if (isNew)
            {
                client.IsMustCall = mustCallCheck.IsChecked;
                client.MustCallSetAt = mustCallCheck.IsChecked ? DateTime.UtcNow : null;
            }
            client.AutoArchiveDays = autoArchiveDays;
            client.CategoryId = (pickerIdx > 0 && pickerIdx - 1 < categories.Count)
                ? categories[pickerIdx - 1].Id
                : (int?)null;
            int? selectedLabelId = leadLabelPicker.SelectedIndex > 0 && leadLabelPicker.SelectedIndex <= labels.Count
                ? labels[leadLabelPicker.SelectedIndex - 1].Id : null;
            bool labelChanged = client.LabelId != selectedLabelId;
            if (isNew) client.LabelId = selectedLabelId;
            await _clientDb.SaveClientAsync(client);
            if (!isNew && labelChanged)
                await new LeadLabelService(_clientDb).SetForLeadsAsync(client.Username, [client.Id], selectedLabelId);
            if (!isNew && mustCallChanged)
                await _clientDb.SetMustCallAsync(client.Username, [client.Id], mustCallCheck.IsChecked);
            await DiagnosticNavigation.PopAsync(Navigation);
            await LoadClientsAsync();
        };

        await DiagnosticNavigation.PushAsync(Navigation, formPage);
        }
        finally
        {
            _isOpeningForm = false;
        }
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

    private sealed class ClientFormPage : LocalizedContentPage
    {
        protected override bool ShowSharedToolbar => false;

        public Action? Localize { get; set; }

        protected override void ApplyLocalizedStrings() => Localize?.Invoke();
    }
}
