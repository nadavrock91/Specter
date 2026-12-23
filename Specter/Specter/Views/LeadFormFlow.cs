using Specter.Models;
using Specter.Services;

namespace Specter.Views;

public enum LeadFormMode { Active, Archived }

public sealed class LeadFormFlow
{
    private readonly Page _host;
    private readonly ClientDatabaseService _clientDb;
    private readonly string _username;
    private readonly Func<Task> _afterSave;
    private readonly bool _archived;
    private bool _isOpeningForm;
    private bool _isLoggingAttempt;

    public LeadFormFlow(Page host, ClientDatabaseService db, string username,
        Func<Task> afterSave, LeadFormMode mode = LeadFormMode.Active)
    {
        _host = host;
        _clientDb = db;
        _username = username;
        _afterSave = afterSave;
        _archived = mode == LeadFormMode.Archived;
    }
    public async Task ShowAsync(Client? existing)
    {
        if (_isOpeningForm) return;
        _isOpeningForm = true;
        try
        {
        bool isNew = existing == null;
        var client = existing ?? new Client
        {
            Username = _username,
            AutoArchiveEnabled = LeadAutoArchiveService.GetPreference().EnabledForNewLeads
        };

        var categories = await _clientDb.GetCategoriesAsync(_username);
        var labels = await new LeadLabelService(_clientDb).GetAsync(_username);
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
                _host, _clientDb, _username);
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
        if (!isNew && !_archived)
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
                    await _afterSave();
                }
                catch (Exception ex)
                {
                    await _host.DisplayAlert(AppStrings.Error, AppStrings.CouldNotLogCall(ex.Message), AppStrings.Ok);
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
                bool confirm = await _host.DisplayAlert(
                    AppStrings.Delete,
                    AppStrings.DeleteMsg(client.Name),
                    AppStrings.Delete,
                    AppStrings.Cancel);
                if (!confirm) return;

                await _clientDb.DeleteClientAsync(client.Id);
                await DiagnosticNavigation.PopAsync(_host.Navigation);
                await _afterSave();
            };
        }

        if (_archived)
        {
            layout.Children.Remove(copyTitleToNotesBtn);
            layout.Children.Remove(closingLabel);
            layout.Children.Remove(closingEntry);
            layout.Children.Remove(autoArchiveEffectiveLabel);
            layout.Children.Remove(autoArchiveDaysLabel);
            layout.Children.Remove(autoArchiveDaysEntry);
            layout.Children.Remove(scheduledDateLabel);
            layout.Children.Remove(dateOffsetScroll);
            layout.Children.Remove(scheduledDatePicker);
            foreach (var row in layout.Children.OfType<HorizontalStackLayout>().ToList())
                layout.Children.Remove(row);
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
                await _host.DisplayAlert(AppStrings.Error, AppStrings.NameRequired, AppStrings.Ok);
                return;
            }

            if (string.IsNullOrWhiteSpace(notesEditor.Text))
            {
                await _host.DisplayAlert(AppStrings.Error, AppStrings.NotesRequired, AppStrings.Ok);
                return;
            }

            bool hasPhone = !string.IsNullOrWhiteSpace(client.PhoneNumber);
            bool hasClientNum = !string.IsNullOrWhiteSpace(client.ClientNumber);

            if (hasPhone && client.PhoneNumber.Length != 10)
            {
                await _host.DisplayAlert(AppStrings.Error, AppStrings.PhoneLengthError, AppStrings.Ok);
                return;
            }
            if (isNew)
            {
                // Only verify if exactly one is filled
                if (hasPhone && !hasClientNum)
                {
                    string confirm = await _host.DisplayPromptAsync(AppStrings.ConfirmPhone,
                        AppStrings.ConfirmPhoneMsg, AppStrings.Ok, AppStrings.Cancel,
                        keyboard: Keyboard.Telephone);
                    if (confirm == null) return;
                    if ((confirm?.Trim() ?? "") != client.PhoneNumber)
                    {
                        await _host.DisplayAlert(AppStrings.Mismatch, AppStrings.PhoneMismatchMsg, AppStrings.Ok);
                        return;
                    }
                }

                if (hasClientNum && !hasPhone)
                {
                    string confirmNum = await _host.DisplayPromptAsync(AppStrings.ConfirmClientNum,
                        AppStrings.ConfirmClientNumMsg, AppStrings.Ok, AppStrings.Cancel,
                        keyboard: Keyboard.Numeric);
                    if (confirmNum == null) return;
                    if ((confirmNum?.Trim() ?? "") != client.ClientNumber)
                    {
                        await _host.DisplayAlert(AppStrings.Mismatch, AppStrings.ClientNumMismatchMsg, AppStrings.Ok);
                        return;
                    }
                }
            }

            client.Title = titleEntry.Text?.Trim() ?? "";
            int pickerIdx = categoryPicker.SelectedIndex;
            client.CategoryId = (pickerIdx > 0 && pickerIdx - 1 < categories.Count)
                ? categories[pickerIdx - 1].Id : (int?)null;
            int? selectedLabelId = leadLabelPicker.SelectedIndex > 0 && leadLabelPicker.SelectedIndex <= labels.Count
                ? labels[leadLabelPicker.SelectedIndex - 1].Id : null;
            if (_archived)
            {
                client.LabelId = selectedLabelId;
                await _clientDb.SaveArchivedClientDetailsAsync(client);
                await DiagnosticNavigation.PopAsync(_host.Navigation);
                await _afterSave();
                return;
            }
            client.ScheduledDate = scheduledDatePicker.Date;
            if (int.TryParse(closingEntry.Text?.Trim(), out int chance) && chance >= 0 && chance <= 100)
                client.ClosingChance = chance;
            else if (!string.IsNullOrWhiteSpace(closingEntry.Text))
            {
                await _host.DisplayAlert(AppStrings.Error, AppStrings.ClosingChanceError, AppStrings.Ok);
                return;
            }
            int? autoArchiveDays = null;
            if (!string.IsNullOrWhiteSpace(autoArchiveDaysEntry.Text))
            {
                if (!int.TryParse(autoArchiveDaysEntry.Text.Trim(), out int parsedDays) || parsedDays < 0)
                {
                    await _host.DisplayAlert(AppStrings.Error, AppStrings.AutoArchiveDaysError, AppStrings.Ok);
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
            bool labelChanged = client.LabelId != selectedLabelId;
            if (isNew) client.LabelId = selectedLabelId;
            await _clientDb.SaveClientAsync(client);
            if (!isNew && labelChanged)
                await new LeadLabelService(_clientDb).SetForLeadsAsync(client.Username, [client.Id], selectedLabelId);
            if (!isNew && mustCallChanged)
                await _clientDb.SetMustCallAsync(client.Username, [client.Id], mustCallCheck.IsChecked);
            await DiagnosticNavigation.PopAsync(_host.Navigation);
            await _afterSave();
        };

        await DiagnosticNavigation.PushAsync(_host.Navigation, formPage);
        }
        finally
        {
            _isOpeningForm = false;
        }
    }
    private sealed class ClientFormPage : LocalizedContentPage
    {
        public Action? Localize { get; set; }
        protected override void ApplyLocalizedStrings() => Localize?.Invoke();
    }
}
