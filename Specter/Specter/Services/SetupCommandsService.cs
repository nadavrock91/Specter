using System.Globalization;
using System.Text;
using System.Text.Json;
using Specter.Models;
using SQLite;

namespace Specter.Services;

public sealed record SetupCommandPreview(string Text, long ChangeCounter,
    IReadOnlyList<string> Changes, IReadOnlyList<string> Deletions,
    IReadOnlyList<string> Errors)
{
    public bool IsValid => Errors.Count == 0;
    public IReadOnlyList<string> Warnings { get; init; } = [];
}

public sealed record SetupCommandDefinition(string Code, string[] Required,
    string[] Optional, string Example)
{
    public string Values => AppStrings.CommandAllowedValuesFor(Code);
}

public sealed class SetupCommandsService
{
    public const string SetChecklistPointsPromptActionCode = AppStrings.SetChecklistPointsPromptActionCode;
    public const string ChecklistPointsPromptSettingCode =
        "ask_points_when_creating_checklist_items";
    public const string SetCalendarDayChipLimitActionCode = AppStrings.SetCalendarDayChipLimitActionCode;
    public const string CalendarDayChipLimitSettingCode = "calendar_day_chip_limit";
    private readonly ClientDatabaseService _database;
    private readonly PointsService _points;
    private readonly string _username;
    private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

    // These definitions drive both the parser and the exported reference.
    public static readonly IReadOnlyList<SetupCommandDefinition> Actions =
    [
        new("add_checklist_item", ["checklist", "label", "type"], [], "{\"action\":\"add_checklist_item\",\"checklist\":\"end_of_shift\",\"label\":\"Actual calls made today\",\"type\":\"number\"}"),
        new("rename_checklist_item", ["item", "label"], [], "{\"action\":\"rename_checklist_item\",\"item\":12,\"label\":\"Actual calls\"}"),
        new("change_checklist_item_type", ["item", "type"], [], "{\"action\":\"change_checklist_item_type\",\"item\":12,\"type\":\"number\"}"),
        new("move_checklist_item", ["item", "position"], [], "{\"action\":\"move_checklist_item\",\"item\":12,\"position\":1}"),
        new("delete_checklist_item", ["item"], [], "{\"action\":\"delete_checklist_item\",\"item\":12}"),
        new("add_reward_rule", ["type", "trigger"], ["stat", "numerator", "denominator", "points_per_unit", "percentage", "points_per_percent", "min_percent", "max_percent", "flat_bonus", "target", "target_percent", "goal_points", "checklist", "enabled", "purpose"], "{\"action\":\"add_reward_rule\",\"type\":\"per_unit\",\"stat\":\"call_attempt\",\"points_per_unit\":1,\"trigger\":\"live\",\"purpose\":\"Log every call\"}"),
        new("edit_reward_rule", ["rule"], ["type", "trigger", "stat", "numerator", "denominator", "points_per_unit", "percentage", "points_per_percent", "min_percent", "max_percent", "flat_bonus", "target", "target_percent", "goal_points", "checklist", "enabled", "purpose"], "{\"action\":\"edit_reward_rule\",\"rule\":8,\"purpose\":\"Log every attempt\"}"),
        new("enable_reward_rule", ["rule"], [], "{\"action\":\"enable_reward_rule\",\"rule\":8}"),
        new("disable_reward_rule", ["rule"], [], "{\"action\":\"disable_reward_rule\",\"rule\":8}"),
        new("move_reward_rule", ["rule", "position"], [], "{\"action\":\"move_reward_rule\",\"rule\":8,\"position\":1}"),
        new("delete_reward_rule", [], ["rule", "match"], "{\"action\":\"delete_reward_rule\",\"match\":\"Call attempts: 50% of today's count\"}"),
        new("show_toolbar_item", ["destination"], [], "{\"action\":\"show_toolbar_item\",\"destination\":\"points\"}"),
        new("hide_toolbar_item", ["destination"], [], "{\"action\":\"hide_toolbar_item\",\"destination\":\"points\"}"),
        new("move_toolbar_item", ["destination", "position"], [], "{\"action\":\"move_toolbar_item\",\"destination\":\"points\",\"position\":1}"),
        new("show_home_button", ["destination"], [], "{\"action\":\"show_home_button\",\"destination\":\"points\"}"),
        new("hide_home_button", ["destination"], [], "{\"action\":\"hide_home_button\",\"destination\":\"points\"}"),
        new("move_home_button", ["destination", "position"], [], "{\"action\":\"move_home_button\",\"destination\":\"points\",\"position\":1}"),
        new("set_home_sort", ["sort"], [], "{\"action\":\"set_home_sort\",\"sort\":\"az\"}"),
        new("pin_home_button", ["destination"], [], "{\"action\":\"pin_home_button\",\"destination\":\"calendar\"}"),
        new("unpin_home_button", ["destination"], [], "{\"action\":\"unpin_home_button\",\"destination\":\"calendar\"}"),
        new("add_category", ["name"], [], "{\"action\":\"add_category\",\"name\":\"Priority\"}"),
        new("rename_category", ["category", "name"], [], "{\"action\":\"rename_category\",\"category\":\"Priority\",\"name\":\"VIP\"}"),
        new("add_style_preset", ["name", "fill_color", "font_color"], [], "{\"action\":\"add_style_preset\",\"name\":\"Blue\",\"fill_color\":\"#1565C0\",\"font_color\":\"#FFFFFF\"}"),
        new("edit_style_preset", ["preset"], ["name", "fill_color", "font_color"], "{\"action\":\"edit_style_preset\",\"preset\":\"Blue\",\"font_color\":\"#EEEEEE\"}"),
        new("move_style_preset", ["preset", "position"], [], "{\"action\":\"move_style_preset\",\"preset\":\"Blue\",\"position\":1}"),
        new("delete_style_preset", ["preset"], [], "{\"action\":\"delete_style_preset\",\"preset\":\"Blue\"}"),
        new("add_label", ["name", "fill_color", "font_color"], ["meaning"], "{\"action\":\"add_label\",\"name\":\"Priority\",\"fill_color\":\"#FFD54F\",\"font_color\":\"#212121\",\"meaning\":\"Call first\"}"),
        new("edit_label", ["label"], ["name", "fill_color", "font_color", "meaning"], "{\"action\":\"edit_label\",\"label\":\"Priority\",\"meaning\":\"Call today\"}"),
        new("move_label", ["label", "position"], [], "{\"action\":\"move_label\",\"label\":\"Priority\",\"position\":1}"),
        new("delete_label", ["label"], [], "{\"action\":\"delete_label\",\"label\":\"Priority\"}"),
        new("add_sale_type", ["name"], [], "{\"action\":\"add_sale_type\",\"name\":\"Renewal\"}"),
        new("rename_sale_type", ["sale_type", "name"], [], "{\"action\":\"rename_sale_type\",\"sale_type\":\"Renewal\",\"name\":\"Upgrade\"}"),
        new("move_sale_type", ["sale_type", "position"], [], "{\"action\":\"move_sale_type\",\"sale_type\":\"Renewal\",\"position\":1}"),
        new("delete_sale_type", ["sale_type"], [], "{\"action\":\"delete_sale_type\",\"sale_type\":\"Renewal\"}"),
        new("set_sale_type_amount", ["sale_type", "amount"], [], "{\"action\":\"set_sale_type_amount\",\"sale_type\":\"Renewal\",\"amount\":125.5}"),
        new("clear_sale_type_amount", ["sale_type"], [], "{\"action\":\"clear_sale_type_amount\",\"sale_type\":\"Renewal\"}"),
        new("set_sale_type_basis", ["sale_type", "basis"], [], "{\"action\":\"set_sale_type_basis\",\"sale_type\":\"Renewal\",\"basis\":\"on_sale\"}"),
        new("add_conduct", ["name"], [], "{\"action\":\"add_conduct\",\"name\":\"Persuasion\"}"),
        new("rename_conduct", ["conduct", "name"], [], "{\"action\":\"rename_conduct\",\"conduct\":\"Persuasion\",\"name\":\"Advice\"}"),
        new("move_conduct", ["conduct", "position"], [], "{\"action\":\"move_conduct\",\"conduct\":\"Persuasion\",\"position\":1}"),
        new("delete_conduct", ["conduct"], [], "{\"action\":\"delete_conduct\",\"conduct\":\"Persuasion\"}"),
        new("add_sales_game_point", ["text", "priority"], ["category"], "{\"action\":\"add_sales_game_point\",\"text\":\"I follow up consistently\",\"priority\":4,\"category\":\"habits\"}"),
        new("edit_sales_game_point", ["point"], ["text", "category"], "{\"action\":\"edit_sales_game_point\",\"point\":1,\"text\":\"I follow up every morning\"}"),
        new("set_sales_game_priority", ["point", "priority"], [], "{\"action\":\"set_sales_game_priority\",\"point\":1,\"priority\":5}"),
        new("archive_sales_game_point", ["point"], [], "{\"action\":\"archive_sales_game_point\",\"point\":1}"),
        new("set_setting", ["name", "value"], [], "{\"action\":\"set_setting\",\"name\":\"auto_archive_default_days\",\"value\":30}"),
        new(SetChecklistPointsPromptActionCode, ["enabled"], [], "{\"action\":\"set_checklist_points_prompt\",\"enabled\":false}"),
        new("set_calendar_default_tab", ["tab"], [], "{\"action\":\"set_calendar_default_tab\",\"tab\":\"sales_not_connected\"}"),
        new(SetCalendarDayChipLimitActionCode, ["limit"], [], "{\"action\":\"set_calendar_day_chip_limit\",\"limit\":4}")
    ];

    public static IReadOnlyList<SetupCommandDefinition> RewardRuleActions =>
        Actions.Where(x => x.Code.EndsWith("_reward_rule", StringComparison.Ordinal)).ToArray();

    public SetupCommandsService(ClientDatabaseService database, PointsService points, string username)
    {
        _database = database; _points = points; _username = username;
    }

    public async Task<SetupCommandPreview> PreviewAsync(string text, bool flagNonRewardRules = false)
    {
        await _points.GetRulesAsync(_database, _username);
        var changes = new List<string>();
        var deletions = new List<string>();
        var errors = new List<string>();
        var connection = await _database.GetConnectionAsync();
        long marker = await SyncChangeTracker.ReadAsync(connection);
        if (!TryParse(text, errors, out var actions))
            return new(text, marker, changes, deletions, errors);
        var warnings = flagNonRewardRules
            ? actions.Select((action, index) => (action, index))
                .Where(x => x.action.ValueKind == JsonValueKind.Object &&
                    x.action.TryGetProperty("action", out var code) && code.ValueKind == JsonValueKind.String &&
                    !RewardRuleActions.Any(definition => definition.Code == code.GetString()))
                .Select(x => AppStrings.RewardDiscussionOtherAction(x.index + 1,
                    x.action.GetProperty("action").GetString() ?? "")).ToArray()
            : [];
        var state = await LoadAsync(connection);
        for (int index = 0; index < actions.Count; index++)
        {
            try
            {
                var candidate = Clone(state);
                var actionChanges = new List<string>();
                var actionDeletions = new List<string>();
                Process(actions[index], candidate, null, actionChanges, actionDeletions);
                state = candidate;
                changes.AddRange(actionChanges);
                deletions.AddRange(actionDeletions);
            }
            catch (Exception exception) { errors.Add(AppStrings.CommandActionError(index + 1, exception.Message)); }
        }
        foreach (string section in state.TouchedChecklists)
            changes.Add(AppStrings.CommandChecklistRecomputed(section));
        try { ValidateDestinationReachability(state); }
        catch (Exception exception) { errors.Add(exception.Message); }
        return new(text, marker, changes, deletions, errors) { Warnings = warnings };
    }

    public async Task ApplyAsync(SetupCommandPreview preview, string text)
    {
        if (!preview.IsValid || !string.Equals(text, preview.Text, StringComparison.Ordinal))
            throw new InvalidOperationException(AppStrings.CommandPreviewAgain);
        var errors = new List<string>();
        if (!TryParse(text, errors, out var actions))
            throw new InvalidOperationException(string.Join(Environment.NewLine, errors));
        var connection = await _database.GetConnectionAsync();
        await connection.RunInTransactionAsync(db =>
        {
            long marker = db.ExecuteScalar<long>("SELECT ChangeCounter FROM sync_change_marker WHERE Id = 1");
            if (marker != preview.ChangeCounter)
                throw new InvalidOperationException(AppStrings.CommandSetupChanged);
            RewardRuleSetService.EnsureInitial(db, _username);
            var state = Load(db);
            var changes = new List<string>();
            var deletions = new List<string>();
            for (int index = 0; index < actions.Count; index++)
            {
                try { Process(actions[index], state, db, changes, deletions); }
                catch (Exception exception)
                { throw new InvalidOperationException(AppStrings.CommandActionError(index + 1, exception.Message), exception); }
            }
            ValidateDestinationReachability(state);
            foreach (string section in state.TouchedChecklists)
                _database.UpdateShiftChecklistCompletion(db, _username, section,
                    DateTime.Today.ToString("yyyy-MM-dd", Invariant), true);
            RewardRuleSetService.CaptureChange(db, _username);
        });
        await LeadSetupSettingsService.ReloadAsync();
        AppToolbarConfiguration.NotifyReload();
        _points.NotifyPointsChanged(_username);
        LeadLabelService.SetCache(await connection.Table<LeadColorLabel>().ToListAsync());
    }

    public async Task<string> BuildReferenceAsync()
    {
        await _points.GetRulesAsync(_database, _username);
        var currentRuleSet = (await new RewardRuleSetService(_database, _username)
            .GetSetsAsync()).Last();
        var state = await LoadAsync(await _database.GetConnectionAsync());
        EnsureToolbar(state, null);
        var builder = new StringBuilder();
        builder.AppendLine(AppStrings.CommandLlmInstruction).AppendLine();
        builder.AppendLine("# " + AppStrings.CommandReferenceTitle).AppendLine();
        builder.AppendLine(AppStrings.CommandReferenceFormat).AppendLine();
        foreach (var action in Actions)
        {
            builder.AppendLine("## `" + action.Code + "`");
            builder.AppendLine(AppStrings.CommandRequiredFields + ": " + string.Join(", ", action.Required));
            builder.AppendLine(AppStrings.CommandOptionalFields + ": " + (action.Optional.Length == 0 ? "—" : string.Join(", ", action.Optional)));
            builder.AppendLine(AppStrings.CommandAllowedValues + ": " + action.Values);
            builder.AppendLine("```json").AppendLine("[" + action.Example + "]").AppendLine("```").AppendLine();
        }
        builder.AppendLine(AppStrings.CommandStatCodes + ": " + string.Join(", ", RewardStatCodes.Available.Concat(
            state.Items.Select(x => RewardStatCodes.ForChecklistItem(x.Id))).Concat(
            state.Items.Where(x => x.ItemType == ShiftChecklistItemTypes.Number)
                .Select(x => RewardStatCodes.ForChecklistNumber(x.Id))).Concat(
            state.SaleTypes.SelectMany(x => new[] { RewardStatCodes.ForSaleType(x.Id),
                RewardStatCodes.ForConnectedSaleType(x.Id) }))));
        builder.AppendLine(AppStrings.CommandChecklistCodes + ": start_of_shift, end_of_shift");
        builder.AppendLine(AppStrings.CommandToolbarCodes + ": " + string.Join(", ", AppToolbarConfiguration.DestinationCodes));
        builder.AppendLine().AppendLine("# " + AppStrings.CommandCurrentSetup);
        builder.AppendLine("## " + AppStrings.CommandChecklistItems);
        foreach (var item in state.Items.OrderBy(i => i.Section).ThenBy(i => i.SortOrder))
            builder.AppendLine($"- {item.Id}: {item.Section}, {item.ItemType}, {item.Text} [{RewardStatCodes.ForChecklistItem(item.Id)}]" +
                (item.ItemType == ShiftChecklistItemTypes.Number
                    ? $" [{RewardStatCodes.ForChecklistNumber(item.Id)}]" : ""));
        builder.AppendLine("## " + AppStrings.RewardRules);
        builder.AppendLine(AppStrings.RewardRuleSetCurrent(currentRuleSet.Number));
        foreach (var rule in state.Rules.OrderBy(r => r.SortOrder))
            builder.AppendLine($"- {rule.Id}: {RuleName(rule, state)} [{rule.TriggerCode}, {rule.ChecklistSection}, {(rule.IsEnabled ? "enabled" : "disabled")}] {AppStrings.RewardPurpose}: {rule.Purpose}");
        builder.AppendLine("## " + AppStrings.ToolbarSettingsHeading);
        foreach (var item in state.Toolbar.OrderBy(i => i.SortOrder))
            builder.AppendLine($"- {item.Id}: {item.DestinationCode}, toolbar={(item.IsVisible ? "visible" : "hidden")} order={item.SortOrder + 1}, home={(item.IsVisibleOnHome ? "visible" : "hidden")} order={item.HomeSortOrder + 1}");
        builder.AppendLine("- home_sort: " + (state.Toolbar.FirstOrDefault(x =>
            x.DestinationCode == AppToolbarConfiguration.HomeCode)?.HomeSortMode ?? HomeSortModes.Az));
        builder.AppendLine("## " + AppStrings.QuickAccessTitle);
        foreach (var pin in state.Pins.OrderBy(x => x.ButtonCode, StringComparer.OrdinalIgnoreCase))
            builder.AppendLine($"- {pin.ButtonCode}, {pin.CreatedAt.ToString("O", Invariant)}");
        builder.AppendLine("## " + AppStrings.CategoriesSettingsHeading);
        foreach (var category in state.Categories) builder.AppendLine($"- {category.Id}: {category.Name}");
        builder.AppendLine("## " + AppStrings.StylePresetsHeading);
        foreach (var preset in state.Presets.OrderBy(p => p.SortOrder))
            builder.AppendLine($"- {preset.Id}: {preset.Name}, {preset.FillColor}, {preset.FontColor}");
        builder.AppendLine("## " + AppStrings.LabelsHeading);
        foreach (var label in state.Labels.OrderBy(x => x.SortOrder))
            builder.AppendLine($"- {label.Id}: {label.Name}, {label.FillColor}, {label.FontColor}, {label.Meaning}");
        builder.AppendLine("## " + AppStrings.SaleTypesHeading);
        foreach (var item in state.SaleTypes.OrderBy(x => x.SortOrder))
            builder.AppendLine(AppStrings.CommandSaleTypeCurrentSetup(item.Id, item.Name,
                item.CommissionAmount, item.PaymentBasis));
        builder.AppendLine("## " + AppStrings.ConductsHeading);
        foreach (var item in state.Conducts.OrderBy(x => x.SortOrder))
            builder.AppendLine($"- {item.Id}: {item.Name}");
        builder.AppendLine("## " + AppStrings.SalesGamePoints);
        foreach (var item in state.SalesGamePoints.OrderByDescending(x => x.Priority))
            builder.AppendLine(AppStrings.SalesGamePointSetup(item.Id, item.Priority,
                item.Category, item.IsArchived, item.Text));
        builder.AppendLine("## " + AppStrings.LeadsSettingsHeading);
        var settings = state.Settings;
        builder.AppendLine($"- expiry_enabled: {settings.ExpiryEnabled.ToString().ToLowerInvariant()}");
        builder.AppendLine($"- expiry_days: {settings.ExpiryDays}");
        builder.AppendLine($"- auto_archive_new_leads: {settings.AutoArchiveNewLeads.ToString().ToLowerInvariant()}");
        builder.AppendLine($"- auto_archive_default_days: {settings.AutoArchiveDefaultDays}");
        builder.AppendLine($"- {ChecklistPointsPromptSettingCode}: {settings.AskPointsWhenCreatingChecklistItems.ToString().ToLowerInvariant()}");
        builder.AppendLine($"- calendar_default_tab: {settings.CalendarDefaultTab}");
        builder.AppendLine($"- {CalendarDayChipLimitSettingCode}: {settings.CalendarDayChipLimit}");
        builder.AppendLine(AppStrings.CommandUnavailableDeviceSettings);
        return builder.ToString();
    }

    private sealed class State
    {
        public List<ShiftChecklistItem> Items = [];
        public List<ShiftChecklistSectionStyle> SectionStyles = [];
        public List<RewardRule> Rules = [];
        public List<ToolbarItemSetting> Toolbar = [];
        public List<HomeQuickAccessSetting> Pins = [];
        public List<ClientCategory> Categories = [];
        public List<StylePreset> Presets = [];
        public List<LeadColorLabel> Labels = [];
        public List<SaleType> SaleTypes = [];
        public List<SaleConduct> Conducts = [];
        public List<SalesGamePoint> SalesGamePoints = [];
        public LeadSetupSettings Settings = new();
        public HashSet<string> TouchedChecklists = [];
        public int NextPreviewId = int.MaxValue;
    }

    private static State Clone(State source)
    {
        static T Copy<T>(T value) => JsonSerializer.Deserialize<T>(JsonSerializer.Serialize(value))!;
        return new State
        {
            Items = source.Items.Select(Copy).ToList(),
            SectionStyles = source.SectionStyles.Select(Copy).ToList(),
            Rules = source.Rules.Select(Copy).ToList(),
            Toolbar = source.Toolbar.Select(Copy).ToList(),
            Pins = source.Pins.Select(Copy).ToList(),
            Categories = source.Categories.Select(Copy).ToList(),
            Presets = source.Presets.Select(Copy).ToList(),
            Labels = source.Labels.Select(Copy).ToList(),
            SaleTypes = source.SaleTypes.Select(Copy).ToList(),
            Conducts = source.Conducts.Select(Copy).ToList(),
            SalesGamePoints = source.SalesGamePoints.Select(Copy).ToList(),
            Settings = Copy(source.Settings),
            TouchedChecklists = new HashSet<string>(source.TouchedChecklists),
            NextPreviewId = source.NextPreviewId
        };
    }

    private async Task<State> LoadAsync(ISQLiteAsyncConnection connection) => new()
    {
        Items = (await connection.Table<ShiftChecklistItem>().Where(x => x.Username == _username && !x.IsDeleted).ToListAsync()),
        SectionStyles = (await connection.Table<ShiftChecklistSectionStyle>().Where(x => x.Username == _username).ToListAsync()),
        Rules = (await connection.Table<RewardRule>().Where(x => x.Username == _username && !x.IsDeleted).ToListAsync()),
        Toolbar = (await connection.Table<ToolbarItemSetting>().Where(x => x.Username == _username).ToListAsync()),
        Pins = (await connection.Table<HomeQuickAccessSetting>().Where(x => x.Username == _username).ToListAsync()),
        Categories = (await connection.Table<ClientCategory>().Where(x => x.Username == _username).ToListAsync()),
        Presets = (await connection.Table<StylePreset>().Where(x => x.Username == _username).ToListAsync()),
        Labels = (await connection.Table<LeadColorLabel>().Where(x => x.Username == _username).ToListAsync()),
        SaleTypes = (await connection.Table<SaleType>().Where(x => x.Username == _username).ToListAsync()),
        Conducts = (await connection.Table<SaleConduct>().Where(x => x.Username == _username).ToListAsync()),
        SalesGamePoints = (await connection.Table<SalesGamePoint>().Where(x => x.Username == _username).ToListAsync()),
        Settings = (await connection.FindAsync<LeadSetupSettings>(_username)) ?? new LeadSetupSettings { Username = _username }
    };

    private State Load(SQLiteConnection db) => new()
    {
        Items = db.Table<ShiftChecklistItem>().Where(x => x.Username == _username && !x.IsDeleted).ToList(),
        SectionStyles = db.Table<ShiftChecklistSectionStyle>().Where(x => x.Username == _username).ToList(),
        Rules = db.Table<RewardRule>().Where(x => x.Username == _username && !x.IsDeleted).ToList(),
        Toolbar = db.Table<ToolbarItemSetting>().Where(x => x.Username == _username).ToList(),
        Pins = db.Table<HomeQuickAccessSetting>().Where(x => x.Username == _username).ToList(),
        Categories = db.Table<ClientCategory>().Where(x => x.Username == _username).ToList(),
        Presets = db.Table<StylePreset>().Where(x => x.Username == _username).ToList(),
        Labels = db.Table<LeadColorLabel>().Where(x => x.Username == _username).ToList(),
        SaleTypes = db.Table<SaleType>().Where(x => x.Username == _username).ToList(),
        Conducts = db.Table<SaleConduct>().Where(x => x.Username == _username).ToList(),
        SalesGamePoints = db.Table<SalesGamePoint>().Where(x => x.Username == _username).ToList(),
        Settings = db.Find<LeadSetupSettings>(_username) ?? new LeadSetupSettings { Username = _username }
    };

    private static bool TryParse(string text, List<string> errors, out List<JsonElement> actions)
    {
        actions = [];
        try
        {
            using var document = JsonDocument.Parse(text);
            if (document.RootElement.ValueKind != JsonValueKind.Array)
                throw new FormatException(AppStrings.CommandArrayRequired);
            actions = document.RootElement.EnumerateArray().Select(x => x.Clone()).ToList();
            if (actions.Count == 0) throw new FormatException(AppStrings.CommandArrayRequired);
            return true;
        }
        catch (JsonException)
        { errors.Add(AppStrings.CommandInvalidJson); return false; }
        catch (FormatException exception)
        { errors.Add(exception.Message); return false; }
    }

    private void Process(JsonElement element, State state, SQLiteConnection? db,
        List<string> changes, List<string> deletions)
    {
        if (element.ValueKind != JsonValueKind.Object)
            throw new FormatException(AppStrings.CommandObjectRequired);
        string code = RequiredString(element, "action");
        var definition = Actions.FirstOrDefault(x => x.Code == code)
            ?? throw new FormatException(AppStrings.CommandUnknownAction(code));
        var allowed = definition.Required.Concat(definition.Optional).Append("action").ToHashSet(StringComparer.Ordinal);
        foreach (var property in element.EnumerateObject())
            if (!allowed.Contains(property.Name)) throw new FormatException(AppStrings.CommandUnknownField(property.Name));
        foreach (var name in definition.Required)
            if (!element.TryGetProperty(name, out _)) throw new FormatException(AppStrings.CommandMissingField(name));
        switch (code)
        {
            case "add_sales_game_point":
            case "edit_sales_game_point":
            case "set_sales_game_priority":
            case "archive_sales_game_point":
            {
                bool add = code == "add_sales_game_point";
                var point = add ? new SalesGamePoint { Username = _username }
                    : Resolve(state.SalesGamePoints, Required(element, "point"), x => x.Id, x => x.Text);
                if (!add && point.IsArchived) throw new FormatException(AppStrings.CommandNoMatch);
                string before = point.Text;
                if (add || code == "edit_sales_game_point")
                {
                    if (element.TryGetProperty("text", out var text)) point.Text = NonBlank(text);
                    if (element.TryGetProperty("category", out var category))
                        point.Category = category.ValueKind == JsonValueKind.String ? category.GetString() ?? "" : throw new FormatException(AppStrings.CommandTextRequired);
                }
                if (add || code == "set_sales_game_priority")
                {
                    int priority = RequiredInt(element, "priority");
                    if (priority is < 1 or > 5) throw new FormatException(AppStrings.SalesGamePriority);
                    point.Priority = priority;
                }
                if (code == "archive_sales_game_point") point.IsArchived = true;
                point.UpdatedAt = DateTime.UtcNow;
                if (db == null && add) point.Id = state.NextPreviewId--;
                if (db != null) { if (add) db.Insert(point); else db.Update(point); }
                if (add) state.SalesGamePoints.Add(point);
                changes.Add(add ? AppStrings.CommandAdded(point.Text) :
                    AppStrings.CommandChanged(point.Text));
                break;
            }
            case "add_checklist_item":
            {
                string section = Section(RequiredString(element, "checklist"));
                string label = RequiredString(element, "label");
                string type = ItemType(RequiredString(element, "type"));
                var item = new ShiftChecklistItem { Username = _username, Section = section,
                    Text = label, ItemType = type,
                    SortOrder = state.Items.Where(x => x.Section == section).Select(x => x.SortOrder).DefaultIfEmpty(-1).Max() + 1 };
                if (db == null) item.Id = state.NextPreviewId--;
                else db.Insert(item);
                state.Items.Add(item); state.TouchedChecklists.Add(section);
                changes.Add(AppStrings.CommandChecklistAdd(label,
                    section == ShiftChecklistSections.Start ? "start_of_shift" : "end_of_shift", type)); break;
            }
            case "rename_checklist_item":
            case "change_checklist_item_type":
            case "move_checklist_item":
            case "delete_checklist_item":
            {
                var item = Resolve(state.Items, Required(element, "item"), x => x.Id, x => x.Text);
                string before = item.Text;
                string beforeType = item.ItemType;
                if (code == "rename_checklist_item") item.Text = RequiredString(element, "label");
                if (code == "change_checklist_item_type")
                {
                    string type = ItemType(RequiredString(element, "type"));
                    if (item.ItemType == ShiftChecklistItemTypes.Number && type != item.ItemType)
                        DisableNumberRules(state, db, item, changes);
                    if (item.ItemType != ShiftChecklistItemTypes.Number && type == ShiftChecklistItemTypes.Number && db != null)
                        db.Execute("DELETE FROM shift_checklist_checks WHERE ChecklistItemId = ? AND Username = ? AND LocalDate = ?", item.Id, _username, DateTime.Today.ToString("yyyy-MM-dd", Invariant));
                    item.ItemType = type;
                }
                if (code == "move_checklist_item") Reorder(state.Items.Where(x => x.Section == item.Section).ToList(), item,
                    RequiredInt(element, "position"), x => x.SortOrder, (x, value) => { x.SortOrder = value; db?.Update(x); });
                if (code == "delete_checklist_item")
                {
                    if (item.ItemType == ShiftChecklistItemTypes.Number) DisableNumberRules(state, db, item, changes);
                    DisableChecklistItemRules(state, db, item, changes);
                    item.IsDeleted = true; state.Items.Remove(item); deletions.Add(AppStrings.CommandDeleted(item.Text));
                }
                else changes.Add(code switch
                {
                    "rename_checklist_item" => AppStrings.CommandValueChange(AppStrings.CommandChecklistItemName, before, item.Text),
                    "change_checklist_item_type" => AppStrings.CommandValueChange(item.Text, beforeType, item.ItemType),
                    _ => AppStrings.CommandPositionChange(item.Text, RequiredInt(element, "position"))
                });
                if (db != null) db.Update(item);
                state.TouchedChecklists.Add(item.Section); break;
            }
            case "add_reward_rule":
            case "edit_reward_rule":
            case "enable_reward_rule":
            case "disable_reward_rule":
            case "move_reward_rule":
            case "delete_reward_rule":
            {
                RewardRule rule;
                if (code == "add_reward_rule")
                {
                    ValidateAddRuleFields(element);
                    rule = new RewardRule { Username = _username, IsEnabled = true,
                        SortOrder = state.Rules.Select(x => x.SortOrder).DefaultIfEmpty(-1).Max() + 1 };
                }
                else
                {
                    JsonElement reference = code == "delete_reward_rule" && element.TryGetProperty("match", out var match)
                        ? match : Required(element, "rule");
                    rule = Resolve(state.Rules, reference, x => x.Id, x => RuleName(x, state));
                }
                string beforeName = code == "add_reward_rule" ? "" : RuleName(rule, state);
                bool beforeEnabled = rule.IsEnabled;
                string beforePurpose = rule.Purpose;
                if (code is "add_reward_rule" or "edit_reward_rule")
                {
                    PatchRule(element, state, rule);
                    ValidateRule(state, rule);
                }
                if (code == "enable_reward_rule") rule.IsEnabled = true;
                if (code == "disable_reward_rule") rule.IsEnabled = false;
                if (code == "move_reward_rule") Reorder(state.Rules, rule, RequiredInt(element, "position"),
                    x => x.SortOrder, (x, value) => { x.SortOrder = value; db?.Update(x); });
                if (code == "delete_reward_rule")
                { rule.IsDeleted = true; rule.IsEnabled = false; state.Rules.Remove(rule); deletions.Add(AppStrings.CommandDeleted(RuleName(rule, state))); }
                else changes.Add(code switch
                {
                    "add_reward_rule" => AppStrings.CommandRewardAdd(RuleName(rule, state)),
                    "move_reward_rule" => AppStrings.CommandPositionChange(RuleName(rule, state), RequiredInt(element, "position")),
                    "enable_reward_rule" or "disable_reward_rule" => AppStrings.CommandValueChange(beforeName, beforeEnabled ? AppStrings.RewardEnabled : AppStrings.RewardDisabled, rule.IsEnabled ? AppStrings.RewardEnabled : AppStrings.RewardDisabled),
                    _ => AppStrings.CommandValueChange(AppStrings.CommandRuleName, beforeName, RuleName(rule, state))
                });
                if ((code is "add_reward_rule" or "edit_reward_rule") && beforePurpose != rule.Purpose)
                    changes.Add(AppStrings.CommandValueChange(AppStrings.RewardPurpose, beforePurpose, rule.Purpose));
                if (db == null && code == "add_reward_rule") rule.Id = state.NextPreviewId--;
                if (db != null) { if (code == "add_reward_rule") db.Insert(rule); else db.Update(rule); }
                if (code == "add_reward_rule") state.Rules.Add(rule);
                break;
            }
            case "set_home_sort":
            {
                EnsureToolbar(state, db);
                string mode = RequiredString(element, "sort");
                if (!HomeSortModes.All.Contains(mode))
                    throw new FormatException(AppStrings.CommandInvalidValue(mode));
                var home = state.Toolbar.Single(x => x.DestinationCode == AppToolbarConfiguration.HomeCode);
                string before = home.HomeSortMode;
                home.HomeSortMode = mode;
                db?.Update(home);
                changes.Add(AppStrings.CommandValueChange(AppStrings.HomeSortLabel,
                    AppStrings.HomeSortName(before), AppStrings.HomeSortName(mode)));
                break;
            }
            case "show_toolbar_item":
            case "hide_toolbar_item":
            case "move_toolbar_item":
            case "show_home_button":
            case "hide_home_button":
            case "move_home_button":
            {
                EnsureToolbar(state, db);
                var item = ResolveDestination(state, Required(element, "destination"));
                string destination = item.DestinationCode;
                if ((code is "hide_toolbar_item" or "move_toolbar_item") &&
                    destination == AppToolbarConfiguration.HomeCode)
                    throw new FormatException(AppStrings.CommandHomeFixed);
                if (code == "show_toolbar_item") item.IsVisible = true;
                if (code == "hide_toolbar_item") item.IsVisible = false;
                if (code == "show_home_button") item.IsVisibleOnHome = true;
                if (code == "hide_home_button") item.IsVisibleOnHome = false;
                if (code == "hide_home_button")
                {
                    state.Pins.RemoveAll(pin => pin.ButtonCode == destination);
                    if (db != null) HomeQuickAccessService.SetPinned(db, _username, destination, false);
                }
                if (code == "move_toolbar_item") Reorder(state.Toolbar
                        .Where(x => x.DestinationCode != AppToolbarConfiguration.HomeCode).ToList(),
                    item, RequiredInt(element, "position"),
                    x => x.SortOrder, (x, value) => { x.SortOrder = value; db?.Update(x); });
                if (code == "move_home_button") Reorder(state.Toolbar, item, RequiredInt(element, "position"),
                    x => x.HomeSortOrder, (x, value) => { x.HomeSortOrder = value; db?.Update(x); });
                if (db != null) db.Update(item);
                changes.Add(code is "move_toolbar_item" or "move_home_button"
                    ? AppStrings.CommandPositionChange(destination, RequiredInt(element, "position"))
                    : code is "show_home_button" or "hide_home_button"
                        ? AppStrings.CommandHomeVisibility(destination, item.IsVisibleOnHome)
                        : AppStrings.CommandToolbarVisibility(destination, item.IsVisible)); break;
            }
            case "pin_home_button":
            case "unpin_home_button":
            {
                EnsureToolbar(state, db);
                var item = ResolveDestination(state, Required(element, "destination"));
                bool pin = code == "pin_home_button";
                if (pin && !item.IsVisibleOnHome)
                    throw new FormatException(AppStrings.HomePinRequiresVisible);
                bool alreadyPinned = state.Pins.Any(x => x.ButtonCode == item.DestinationCode);
                if (pin != alreadyPinned)
                {
                    if (db != null)
                        HomeQuickAccessService.SetPinned(db, _username, item.DestinationCode, pin);
                    state.Pins.RemoveAll(x => x.ButtonCode == item.DestinationCode);
                    if (pin) state.Pins.Add(new HomeQuickAccessSetting { Username = _username,
                        ButtonCode = item.DestinationCode, CreatedAt = DateTime.UtcNow });
                }
                changes.Add(AppStrings.CommandHomePinChange(
                    AppStrings.HomeDestination(item.DestinationCode), pin));
                break;
            }
            case "add_category":
            case "rename_category":
            {
                string name = RequiredString(element, "name");
                if (code == "add_category")
                {
                    var category = new ClientCategory { Username = _username, Name = name };
                    if (db == null) category.Id = state.NextPreviewId--; else db.Insert(category);
                    state.Categories.Add(category); changes.Add(AppStrings.CommandAdded(name));
                }
                else
                {
                    var category = Resolve(state.Categories, Required(element, "category"), x => x.Id, x => x.Name);
                    string before = category.Name;
                    category.Name = name; db?.Update(category);
                    changes.Add(AppStrings.CommandValueChange(AppStrings.CommandCategoryName, before, name));
                }
                break;
            }
            case "add_style_preset":
            case "edit_style_preset":
            case "move_style_preset":
            case "delete_style_preset":
            {
                StylePreset preset;
                if (code == "add_style_preset")
                    preset = new StylePreset { Username = _username,
                        SortOrder = state.Presets.Select(x => x.SortOrder).DefaultIfEmpty(-1).Max() + 1 };
                else preset = Resolve(state.Presets, Required(element, "preset"), x => x.Id, x => x.Name);
                string beforePreset = code == "add_style_preset" ? "" :
                    $"{preset.Name} ({preset.FillColor}, {preset.FontColor})";
                if (code is "add_style_preset" or "edit_style_preset")
                {
                    if (element.TryGetProperty("name", out var name)) preset.Name = NonBlank(name);
                    if (element.TryGetProperty("fill_color", out var fill)) preset.FillColor = ColorValue(fill);
                    if (element.TryGetProperty("font_color", out var font)) preset.FontColor = ColorValue(font);
                }
                if (code == "move_style_preset") Reorder(state.Presets, preset, RequiredInt(element, "position"),
                    x => x.SortOrder, (x, value) => { x.SortOrder = value; db?.Update(x); });
                if (code == "delete_style_preset")
                {
                    foreach (var item in state.Items.Where(x => x.StylePresetId == preset.Id))
                        changes.Add(AppStrings.CommandStyleCleared(item.Text));
                    foreach (var sectionStyle in state.SectionStyles.Where(x => x.StylePresetId == preset.Id))
                        changes.Add(AppStrings.CommandStyleCleared(sectionStyle.Section));
                    if (db != null)
                    {
                        db.Execute("UPDATE shift_checklist_items SET StylePresetId = NULL, CustomFillColor = NULL, CustomFontColor = NULL WHERE StylePresetId = ? AND Username = ?", preset.Id, _username);
                        db.Execute("UPDATE shift_checklist_section_styles SET StylePresetId = NULL, CustomFillColor = NULL, CustomFontColor = NULL WHERE StylePresetId = ? AND Username = ?", preset.Id, _username);
                        db.Delete(preset);
                    }
                    state.Presets.Remove(preset); deletions.Add(AppStrings.CommandDeleted(preset.Name));
                }
                else
                {
                    if (db == null && code == "add_style_preset") preset.Id = state.NextPreviewId--;
                    if (db != null) { if (code == "add_style_preset") db.Insert(preset); else db.Update(preset); }
                    if (code == "add_style_preset") state.Presets.Add(preset);
                    changes.Add(code switch
                    {
                        "add_style_preset" => AppStrings.CommandAdded($"{preset.Name} ({preset.FillColor}, {preset.FontColor})"),
                        "move_style_preset" => AppStrings.CommandPositionChange(preset.Name, RequiredInt(element, "position")),
                        _ => AppStrings.CommandValueChange(AppStrings.CommandPresetName, beforePreset,
                            $"{preset.Name} ({preset.FillColor}, {preset.FontColor})")
                    });
                }
                break;
            }
            case "add_label":
            case "edit_label":
            case "move_label":
            case "delete_label":
            {
                LeadColorLabel label = code == "add_label"
                    ? new LeadColorLabel { Username = _username,
                        SortOrder = state.Labels.Select(x => x.SortOrder).DefaultIfEmpty(-1).Max() + 1 }
                    : Resolve(state.Labels, Required(element, "label"), x => x.Id, x => x.Name);
                string before = $"{label.Name}, {label.FillColor}, {label.FontColor}, {label.Meaning}";
                if (code == "add_label")
                {
                    label.Name = RequiredString(element, "name");
                    label.FillColor = ColorValue(Required(element, "fill_color"));
                    label.FontColor = ColorValue(Required(element, "font_color"));
                }
                else if (code == "edit_label")
                {
                    if (element.TryGetProperty("name", out var name)) label.Name = NonBlank(name);
                    if (element.TryGetProperty("fill_color", out var fill)) label.FillColor = ColorValue(fill);
                    if (element.TryGetProperty("font_color", out var font)) label.FontColor = ColorValue(font);
                }
                if (element.TryGetProperty("meaning", out var meaning))
                    label.Meaning = meaning.ValueKind == JsonValueKind.String
                        ? meaning.GetString() ?? "" : throw new FormatException(AppStrings.CommandTextRequired);
                if (code == "move_label") Reorder(state.Labels, label,
                    RequiredInt(element, "position"), x => x.SortOrder,
                    (x, value) => { x.SortOrder = value; db?.Update(x); });
                if (code == "delete_label")
                {
                    if (db != null)
                    {
                        db.Execute("UPDATE clients SET LabelId = NULL WHERE Username = ? AND LabelId = ?",
                            _username, label.Id);
                        db.Delete(label);
                    }
                    state.Labels.Remove(label);
                    deletions.Add(AppStrings.CommandDeleted(label.Name));
                }
                else
                {
                    if (db == null && code == "add_label") label.Id = state.NextPreviewId--;
                    if (db != null)
                    {
                        if (code == "add_label") db.Insert(label); else db.Update(label);
                    }
                    if (code == "add_label") state.Labels.Add(label);
                    changes.Add(code switch
                    {
                        "move_label" => AppStrings.CommandPositionChange(label.Name, RequiredInt(element, "position")),
                        "edit_label" => AppStrings.CommandValueChange(AppStrings.LabelsHeading,
                            before, $"{label.Name}, {label.FillColor}, {label.FontColor}, {label.Meaning}"),
                        _ => AppStrings.CommandAdded(label.Name)
                    });
                }
                break;
            }
            case "add_sale_type":
            case "rename_sale_type":
            case "move_sale_type":
            case "delete_sale_type":
            case "set_sale_type_amount":
            case "clear_sale_type_amount":
            case "set_sale_type_basis":
            {
                bool add = code == "add_sale_type", delete = code == "delete_sale_type";
                var item = add
                    ? new SaleType { Username = _username,
                        SortOrder = state.SaleTypes.Select(x => x.SortOrder).DefaultIfEmpty(-1).Max() + 1 }
                    : Resolve(state.SaleTypes, Required(element, "sale_type"), x => x.Id, x => x.Name);
                string before = item.Name;
                string beforeCommission = AppStrings.SaleTypeCommissionSummary(
                    item.CommissionAmount, item.PaymentBasis);
                if (add || code == "rename_sale_type") item.Name = RequiredString(element, "name");
                if (code == "set_sale_type_amount")
                {
                    var value = Required(element, "amount");
                    if (value.ValueKind != JsonValueKind.Number || !value.TryGetDecimal(out decimal amount))
                        throw new FormatException(AppStrings.CommandDecimalRequired);
                    item.CommissionAmount = amount;
                }
                if (code == "clear_sale_type_amount") item.CommissionAmount = null;
                if (code == "set_sale_type_basis")
                {
                    string basis = RequiredString(element, "basis");
                    if (basis is not (SaleTypePaymentBasis.OnSale or SaleTypePaymentBasis.OnConnection))
                        throw new FormatException(AppStrings.CommandInvalidValue(basis));
                    item.PaymentBasis = basis;
                }
                if (code == "move_sale_type") Reorder(state.SaleTypes, item,
                    RequiredInt(element, "position"), x => x.SortOrder,
                    (x, value) => { x.SortOrder = value; db?.Update(x); });
                if (delete)
                {
                    if (db != null)
                    {
                        var saleIds = db.Table<SaleTypeLink>().Where(x => x.TypeId == item.Id)
                            .ToList().Select(x => x.SaleId).Distinct().ToArray();
                        db.Execute("DELETE FROM sale_type_links WHERE TypeId = ?", item.Id);
                        db.Delete(item);
                        foreach (int saleId in saleIds)
                        {
                            var sale = db.Find<Sale>(saleId);
                            if (sale == null || sale.Username != _username) continue;
                            var remaining = db.Table<SaleTypeLink>().Where(x => x.SaleId == saleId)
                                .ToList().Select(x => x.TypeId).ToArray();
                            _points.SyncSaleOccurrences(db, _username, saleId, sale, remaining);
                        }
                    }
                    state.SaleTypes.Remove(item);
                    deletions.Add(AppStrings.CommandDeleted(item.Name));
                }
                else
                {
                    if (db == null && add) item.Id = state.NextPreviewId--;
                    if (db != null) { if (add) db.Insert(item); else db.Update(item); }
                    if (add) state.SaleTypes.Add(item);
                    changes.Add(code switch
                    {
                        "move_sale_type" => AppStrings.CommandPositionChange(item.Name, RequiredInt(element, "position")),
                        "rename_sale_type" => AppStrings.CommandValueChange(AppStrings.SaleTypesHeading, before, item.Name),
                        "set_sale_type_amount" or "clear_sale_type_amount" or "set_sale_type_basis" =>
                            AppStrings.CommandValueChange(item.Name, beforeCommission,
                                AppStrings.SaleTypeCommissionSummary(item.CommissionAmount, item.PaymentBasis)),
                        _ => AppStrings.CommandAdded(item.Name)
                    });
                }
                break;
            }
            case "add_conduct":
            case "rename_conduct":
            case "move_conduct":
            case "delete_conduct":
            {
                bool add = code == "add_conduct", delete = code == "delete_conduct";
                var item = add
                    ? new SaleConduct { Username = _username,
                        SortOrder = state.Conducts.Select(x => x.SortOrder).DefaultIfEmpty(-1).Max() + 1 }
                    : Resolve(state.Conducts, Required(element, "conduct"), x => x.Id, x => x.Name);
                string before = item.Name;
                if (add || code == "rename_conduct") item.Name = RequiredString(element, "name");
                if (code == "move_conduct") Reorder(state.Conducts, item,
                    RequiredInt(element, "position"), x => x.SortOrder,
                    (x, value) => { x.SortOrder = value; db?.Update(x); });
                if (delete)
                {
                    if (db != null)
                    {
                        db.Execute("DELETE FROM sale_conduct_links WHERE ConductId = ?", item.Id);
                        db.Delete(item);
                    }
                    state.Conducts.Remove(item);
                    deletions.Add(AppStrings.CommandDeleted(item.Name));
                }
                else
                {
                    if (db == null && add) item.Id = state.NextPreviewId--;
                    if (db != null) { if (add) db.Insert(item); else db.Update(item); }
                    if (add) state.Conducts.Add(item);
                    changes.Add(code switch
                    {
                        "move_conduct" => AppStrings.CommandPositionChange(item.Name, RequiredInt(element, "position")),
                        "rename_conduct" => AppStrings.CommandValueChange(AppStrings.ConductsHeading, before, item.Name),
                        _ => AppStrings.CommandAdded(item.Name)
                    });
                }
                break;
            }
            case SetChecklistPointsPromptActionCode:
            {
                state.Settings.AskPointsWhenCreatingChecklistItems =
                    Boolean(Required(element, "enabled"));
                if (db != null) db.InsertOrReplace(state.Settings);
                changes.Add(AppStrings.CommandSettingValue(
                    ChecklistPointsPromptSettingCode,
                    state.Settings.AskPointsWhenCreatingChecklistItems.ToString().ToLowerInvariant()));
                break;
            }
            case "set_calendar_default_tab":
            {
                string tab = RequiredString(element, "tab");
                if (tab != CalendarDefaultTabs.Leads && tab != CalendarDefaultTabs.SalesNotConnected)
                    throw new FormatException(AppStrings.CommandInvalidValue(tab));
                state.Settings.CalendarDefaultTab = tab;
                if (db != null) db.InsertOrReplace(state.Settings);
                changes.Add(AppStrings.CommandSettingValue("calendar_default_tab", tab));
                break;
            }
            case SetCalendarDayChipLimitActionCode:
            {
                int limit = Number(Required(element, "limit"));
                if (!CalendarDayChipLimit.IsAllowed(limit))
                    throw new FormatException(AppStrings.CommandInvalidValue(limit.ToString(Invariant)));
                state.Settings.CalendarDayChipLimit = limit;
                if (db != null) db.InsertOrReplace(state.Settings);
                changes.Add(AppStrings.CommandSettingValue(CalendarDayChipLimitSettingCode,
                    limit.ToString(Invariant)));
                break;
            }
            case "set_setting":
            {
                string name = RequiredString(element, "name");
                if (!LeadSetupSettingsService.SettingNames.Contains(name))
                    throw new FormatException(AppStrings.CommandInvalidValue(name));
                var value = Required(element, "value");
                switch (name)
                {
                    case "expiry_enabled": state.Settings.ExpiryEnabled = Boolean(value); break;
                    case "expiry_days": state.Settings.ExpiryDays = Math.Clamp(Number(value), 0, 36500); break;
                    case "auto_archive_new_leads": state.Settings.AutoArchiveNewLeads = Boolean(value); break;
                    case "auto_archive_default_days": state.Settings.AutoArchiveDefaultDays = NonNegative(value); break;
                    default: throw new FormatException(AppStrings.CommandInvalidValue(name));
                }
                if (db != null) db.InsertOrReplace(state.Settings);
                changes.Add(AppStrings.CommandSettingValue(name, name switch
                {
                    "expiry_enabled" => state.Settings.ExpiryEnabled.ToString().ToLowerInvariant(),
                    "expiry_days" => state.Settings.ExpiryDays.ToString(Invariant),
                    "auto_archive_new_leads" => state.Settings.AutoArchiveNewLeads.ToString().ToLowerInvariant(),
                    _ => state.Settings.AutoArchiveDefaultDays.ToString(Invariant)
                })); break;
            }
        }
    }

    private void DisableNumberRules(State state, SQLiteConnection? db, ShiftChecklistItem item, List<string> changes)
    {
        string code = RewardStatCodes.ForChecklistNumber(item.Id);
        foreach (var rule in state.Rules.Where(x => x.IsEnabled && (x.StatCode == code || x.DenominatorStatCode == code)))
        {
            rule.IsEnabled = false; db?.Update(rule);
            changes.Add(AppStrings.CommandRuleDisabled(RuleName(rule, state)));
        }
    }

    private void DisableChecklistItemRules(State state, SQLiteConnection? db,
        ShiftChecklistItem item, List<string> changes)
    {
        string code = RewardStatCodes.ForChecklistItem(item.Id);
        foreach (var rule in state.Rules.Where(x => x.IsEnabled &&
            (x.StatCode == code || x.DenominatorStatCode == code)))
        {
            rule.IsEnabled = false; db?.Update(rule);
            changes.Add(AppStrings.CommandRuleDisabled(RuleName(rule, state)));
        }
    }

    private static ToolbarItemSetting ResolveDestination(State state, JsonElement reference)
    {
        if (reference.ValueKind == JsonValueKind.String &&
            AppToolbarConfiguration.DestinationCodes.Contains(reference.GetString() ?? ""))
            return state.Toolbar.Single(x => x.DestinationCode == reference.GetString());
        return Resolve(state.Toolbar, reference, x => x.Id,
            x => AppStrings.ToolbarDestination(x.DestinationCode));
    }

    private void EnsureToolbar(State state, SQLiteConnection? db)
    {
        foreach (var row in AppToolbarConfiguration.DefaultRows)
        {
            if (state.Toolbar.Any(x => x.DestinationCode == row.DestinationCode)) continue;
            row.Username = _username;
            if (state.Toolbar.Count > 0 && row.DestinationCode != AppToolbarConfiguration.HomeCode)
                row.SortOrder = state.Toolbar.Max(x => x.SortOrder) + 1;
            if (db != null) db.Insert(row);
            state.Toolbar.Add(row);
        }
    }

    private static void ValidateDestinationReachability(State state)
    {
        foreach (string code in new[] { AppToolbarConfiguration.SettingsCode,
                     AppToolbarConfiguration.LogoutCode })
        {
            var item = state.Toolbar.FirstOrDefault(item => item.DestinationCode == code);
            if (item != null && !item.IsVisible && !item.IsVisibleOnHome)
                throw new InvalidOperationException(code == AppToolbarConfiguration.SettingsCode
                    ? AppStrings.KeepSettingsReachable : AppStrings.KeepLogoutReachable);
        }
    }

    private static void Reorder<T>(List<T> items, T item, int position,
        Func<T, int> order, Action<T, int> save)
    {
        var sorted = items.OrderBy(order).ToList();
        if (position < 1 || position > sorted.Count)
            throw new FormatException(AppStrings.CommandInvalidPosition);
        sorted.Remove(item);
        sorted.Insert(position - 1, item);
        for (int index = 0; index < sorted.Count; index++) save(sorted[index], index);
    }

    private static T Resolve<T>(IEnumerable<T> items, JsonElement reference,
        Func<T, int> id, Func<T, string> label)
    {
        List<T> matches;
        if (reference.ValueKind == JsonValueKind.Number && reference.TryGetInt32(out int number))
            matches = items.Where(x => id(x) == number).ToList();
        else if (reference.ValueKind == JsonValueKind.String)
        {
            string text = reference.GetString() ?? "";
            matches = items.Where(x => string.Equals(label(x), text, StringComparison.Ordinal)).ToList();
        }
        else throw new FormatException(AppStrings.CommandReferenceRequired);
        if (matches.Count != 1) throw new FormatException(matches.Count == 0
            ? AppStrings.CommandNoMatch : AppStrings.CommandAmbiguousMatch);
        return matches[0];
    }

    private static string Section(string code) => code switch
    {
        "start_of_shift" => ShiftChecklistSections.Start,
        "end_of_shift" => ShiftChecklistSections.End,
        _ => throw new FormatException(AppStrings.CommandInvalidValue(code))
    };
    private static string ItemType(string code) => code is ShiftChecklistItemTypes.Tick or ShiftChecklistItemTypes.Number
        ? code : throw new FormatException(AppStrings.CommandInvalidValue(code));

    private static void PatchRule(JsonElement element, State state, RewardRule rule)
    {
        if (element.TryGetProperty("type", out var type)) rule.RuleType = NonBlank(type);
        if (element.TryGetProperty("trigger", out var trigger)) rule.TriggerCode = NonBlank(trigger);
        if (element.TryGetProperty("checklist", out var checklist)) rule.ChecklistSection = Section(NonBlank(checklist));
        if (rule.TriggerCode == RewardTriggerCodes.Live) rule.ChecklistSection = "";
        if (element.TryGetProperty("stat", out var stat)) rule.StatCode = StatCode(stat, state);
        if (element.TryGetProperty("numerator", out var numerator)) rule.StatCode = StatCode(numerator, state);
        if (element.TryGetProperty("denominator", out var denominator)) rule.DenominatorStatCode = StatCode(denominator, state);
        if (element.TryGetProperty("points_per_unit", out var perUnit)) rule.PointsPerUnit = Number(perUnit);
        if (element.TryGetProperty("percentage", out var percentage)) rule.Percentage = DecimalText(percentage);
        if (element.TryGetProperty("points_per_percent", out var rate)) rule.PointsPerPercentagePoint = DecimalText(rate);
        if (element.TryGetProperty("min_percent", out var minimum)) rule.MinimumPercentage = OptionalDecimal(minimum);
        if (element.TryGetProperty("max_percent", out var maximum)) rule.MaximumPercentage = OptionalDecimal(maximum);
        if (element.TryGetProperty("flat_bonus", out var bonus)) rule.FlatBonus = Number(bonus);
        if (element.TryGetProperty("target", out var target)) rule.TargetCount = Number(target);
        if (element.TryGetProperty("target_percent", out var targetPercent)) rule.TargetPercentage = DecimalText(targetPercent);
        if (element.TryGetProperty("goal_points", out var goalPoints)) rule.GoalPoints = Number(goalPoints);
        if (element.TryGetProperty("enabled", out var enabled)) rule.IsEnabled = Boolean(enabled);
        if (element.TryGetProperty("purpose", out var purpose))
            rule.Purpose = purpose.ValueKind == JsonValueKind.Null ? "" : purpose.GetString()
                ?? throw new FormatException(AppStrings.CommandInvalidValue("purpose"));
    }

    private static void ValidateAddRuleFields(JsonElement element)
    {
        string type = RequiredString(element, "type");
        string trigger = RequiredString(element, "trigger");
        if (trigger == RewardTriggerCodes.Checklist) Required(element, "checklist");
        if (type == RewardRuleTypes.Ratio)
        {
            Required(element, "numerator");
            Required(element, "denominator");
            Required(element, "points_per_percent");
        }
        else
        {
            Required(element, "stat");
            switch (type)
            {
                case RewardRuleTypes.PerUnit: Required(element, "points_per_unit"); break;
                case RewardRuleTypes.PercentOfStat: Required(element, "percentage"); break;
                case RewardRuleTypes.DailyGoal:
                    Required(element, "target");
                    Required(element, "target_percent");
                    Required(element, "goal_points");
                    break;
                default: throw new FormatException(AppStrings.CommandInvalidValue(type));
            }
        }
    }

    private static void ValidateRule(State state, RewardRule rule)
    {
        bool statValid = RewardStatCodes.Available.Contains(rule.StatCode) ||
            (RewardStatCodes.TryGetChecklistItemId(rule.StatCode, out int checklistItemId) &&
                state.Items.Any(x => x.Id == checklistItemId)) ||
            (RewardStatCodes.TryGetSaleTypeId(rule.StatCode, out int saleTypeId) &&
                state.SaleTypes.Any(x => x.Id == saleTypeId)) ||
            (RewardStatCodes.TryGetChecklistNumberId(rule.StatCode, out int numberId) &&
                state.Items.Any(x => x.Id == numberId && x.ItemType == ShiftChecklistItemTypes.Number));
        bool denominatorValid = rule.RuleType != RewardRuleTypes.Ratio ||
            RewardStatCodes.Available.Contains(rule.DenominatorStatCode) ||
            (RewardStatCodes.TryGetChecklistItemId(rule.DenominatorStatCode, out int denominatorItemId) &&
                state.Items.Any(x => x.Id == denominatorItemId)) ||
            (RewardStatCodes.TryGetSaleTypeId(rule.DenominatorStatCode, out int denominatorTypeId) &&
                state.SaleTypes.Any(x => x.Id == denominatorTypeId)) ||
            (RewardStatCodes.TryGetChecklistNumberId(rule.DenominatorStatCode, out int denominatorId) &&
                state.Items.Any(x => x.Id == denominatorId && x.ItemType == ShiftChecklistItemTypes.Number));
        bool decimalValid(string value) => decimal.TryParse(value, NumberStyles.Float, Invariant, out _);
        if (!statValid || !denominatorValid ||
            rule.RuleType is not (RewardRuleTypes.PerUnit or RewardRuleTypes.PercentOfStat or RewardRuleTypes.Ratio or RewardRuleTypes.DailyGoal) ||
            rule.TriggerCode is not (RewardTriggerCodes.Live or RewardTriggerCodes.Checklist) ||
            (rule.TriggerCode == RewardTriggerCodes.Checklist && rule.ChecklistSection is not (ShiftChecklistSections.Start or ShiftChecklistSections.End)) ||
            (rule.RuleType == RewardRuleTypes.PercentOfStat && !decimalValid(rule.Percentage)) ||
            (rule.RuleType == RewardRuleTypes.Ratio && (!decimalValid(rule.PointsPerPercentagePoint) ||
                (rule.MinimumPercentage.Length > 0 && !decimalValid(rule.MinimumPercentage)) ||
                (rule.MaximumPercentage.Length > 0 && !decimalValid(rule.MaximumPercentage)))) ||
            (rule.RuleType == RewardRuleTypes.DailyGoal && (rule.TargetCount <= 0 || !decimalValid(rule.TargetPercentage))))
            throw new FormatException(AppStrings.RewardRuleInvalid);
    }

    private static string StatCode(JsonElement value, State state)
    {
        if (value.ValueKind == JsonValueKind.String)
        {
            string code = value.GetString() ?? "";
            return code == "call_attempts" ? RewardStatCodes.CallAttempt : code;
        }
        if (value.ValueKind == JsonValueKind.Object && value.TryGetProperty("checklist_number_item", out var reference))
        {
            if (value.EnumerateObject().Count() != 1)
                throw new FormatException(AppStrings.CommandInvalidStat);
            var item = Resolve(state.Items, reference, x => x.Id, x => x.Text);
            if (item.ItemType != ShiftChecklistItemTypes.Number) throw new FormatException(AppStrings.CommandNumberItemRequired);
            return RewardStatCodes.ForChecklistNumber(item.Id);
        }
        throw new FormatException(AppStrings.CommandInvalidStat);
    }

    private static string RuleName(RewardRule rule, State state)
    {
        string name(string code) => RewardStatCodes.TryGetChecklistNumberId(code, out int id)
            ? state.Items.FirstOrDefault(x => x.Id == id)?.Text ?? code
            : RewardStatCodes.TryGetChecklistItemId(code, out int checklistItemId)
                ? state.Items.FirstOrDefault(x => x.Id == checklistItemId) is { } item
                    ? AppStrings.ChecklistItemStatName(item.Text, item.Section) : code
            : RewardStatCodes.TryGetSaleTypeId(code, out int saleTypeId)
                ? AppStrings.RewardSaleTypeStatName(state.SaleTypes.FirstOrDefault(x => x.Id == saleTypeId)?.Name ?? code,
                    code.StartsWith(RewardStatCodes.SaleConnectedTypePrefix, StringComparison.Ordinal))
            : AppStrings.RewardStatName(code);
        return AppStrings.RewardRuleDetails(rule.RuleType, name(rule.StatCode), name(rule.DenominatorStatCode),
            rule.RuleType == RewardRuleTypes.DailyGoal ? rule.TargetPercentage : rule.Percentage,
            rule.PointsPerPercentagePoint, rule.MinimumPercentage, rule.FlatBonus,
            rule.TargetCount, rule.GoalPoints, rule.PointsPerUnit, rule.MaximumPercentage);
    }

    private static JsonElement Required(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) ? value : throw new FormatException(AppStrings.CommandMissingField(name));
    private static string RequiredString(JsonElement element, string name) => NonBlank(Required(element, name));
    private static string NonBlank(JsonElement value) => value.ValueKind == JsonValueKind.String &&
        !string.IsNullOrWhiteSpace(value.GetString()) ? value.GetString()!
        : throw new FormatException(AppStrings.CommandTextRequired);
    private static int RequiredInt(JsonElement element, string name) => Number(Required(element, name));
    private static int Number(JsonElement value) => value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out int number)
        ? number : throw new FormatException(AppStrings.CommandIntegerRequired);
    private static int NonNegative(JsonElement value)
    {
        int number = Number(value);
        return number >= 0 ? number : throw new FormatException(AppStrings.CommandNonNegativeRequired);
    }
    private static bool Boolean(JsonElement value) => value.ValueKind switch
    {
        JsonValueKind.True => true, JsonValueKind.False => false,
        _ => throw new FormatException(AppStrings.CommandBooleanRequired)
    };
    private static string DecimalText(JsonElement value) => value.ValueKind == JsonValueKind.Number &&
        value.TryGetDecimal(out decimal number) ? number.ToString(Invariant)
        : throw new FormatException(AppStrings.CommandDecimalRequired);
    private static string OptionalDecimal(JsonElement value) => value.ValueKind == JsonValueKind.Null ? "" : DecimalText(value);
    private static string ColorValue(JsonElement value) => StylePresetService.TryNormalizeHex(NonBlank(value), out string normalized)
        ? normalized : throw new FormatException(AppStrings.CommandInvalidColor);
}
