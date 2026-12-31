using Specter.Models;
using Specter.Services;
using SQLite;

namespace Specter.Tests;

public sealed class DatabaseTests
{
    [Fact]
    public async Task ChecklistOccurrenceMigrationReplacesOldSourceIndexAndRestoresMissingDay()
    {
        await using var test = new TestDatabase();
        await test.Clients.AddShiftChecklistItemAsync(TestDatabase.Username,
            ShiftChecklistSections.Start, "Review calls", ShiftChecklistItemTypes.Tick);
        var item = Assert.Single(await test.Clients.GetShiftChecklistItemsAsync(TestDatabase.Username));
        await test.Points.SetChecklistItemPointsAsync(test.Clients, TestDatabase.Username, item.Id, 6);
        var first = new DateTime(2025, 5, 1);
        var second = first.AddDays(1);
        await test.Clients.SetShiftChecklistItemCheckedAsync(item.Id, TestDatabase.Username, first, true);
        var connection = await test.Clients.GetConnectionAsync();
        string code = RewardStatCodes.ForChecklistItem(item.Id);
        int originalEventId = await connection.ExecuteScalarAsync<int>(
            "SELECT Id FROM point_events WHERE Username = ? AND StatCode = ? AND LocalDate = ?",
            TestDatabase.Username, code, "2025-05-01");
        await connection.ExecuteAsync(
            "INSERT INTO shift_checklist_checks (ChecklistItemId, Username, LocalDate) VALUES (?, ?, ?)",
            item.Id, TestDatabase.Username, "2025-05-02");
        await connection.ExecuteAsync("DELETE FROM checklist_item_occurrence_migration WHERE Id = 1");
        await connection.ExecuteAsync("DROP INDEX IX_stat_occurrences_source");
        await connection.ExecuteAsync(
            "CREATE UNIQUE INDEX IX_stat_occurrences_source ON stat_occurrences (SourceKind, SourceId) WHERE SourceKind <> '' AND SourceId IS NOT NULL");
        await test.Clients.CloseConnectionAsync();

        connection = await test.Clients.GetConnectionAsync();
        foreach (string day in new[] { "2025-05-01", "2025-05-02" })
        {
            Assert.Equal(1, await connection.ExecuteScalarAsync<int>(
                "SELECT COUNT(*) FROM stat_occurrences WHERE Username = ? AND StatCode = ? AND LocalDate = ?",
                TestDatabase.Username, code, day));
            Assert.Equal(6, await connection.ExecuteScalarAsync<int>(
                "SELECT COALESCE(SUM(Points), 0) FROM point_events WHERE Username = ? AND StatCode = ? AND LocalDate = ?",
                TestDatabase.Username, code, day));
        }
        Assert.Equal(originalEventId, await connection.ExecuteScalarAsync<int>(
            "SELECT Id FROM point_events WHERE Username = ? AND StatCode = ? AND LocalDate = ?",
            TestDatabase.Username, code, "2025-05-01"));
        Assert.Contains("LocalDate", await connection.ExecuteScalarAsync<string>(
            "SELECT sql FROM sqlite_master WHERE type = 'index' AND name = 'IX_stat_occurrences_source'"));
    }

    [Fact]
    public async Task ChecklistOccurrenceMigrationRepairsDuplicateMissingAndStaleRows()
    {
        await using var test = new TestDatabase();
        await test.Clients.AddShiftChecklistItemAsync(TestDatabase.Username,
            ShiftChecklistSections.End, "Review calls", ShiftChecklistItemTypes.Tick);
        var item = Assert.Single(await test.Clients.GetShiftChecklistItemsAsync(TestDatabase.Username));
        await test.Points.SetChecklistItemPointsAsync(test.Clients, TestDatabase.Username, item.Id, 5);
        var first = new DateTime(2025, 5, 1);
        var second = first.AddDays(1);
        await test.Clients.SetShiftChecklistItemCheckedAsync(item.Id, TestDatabase.Username, first, true);
        await test.Clients.SetShiftChecklistItemCheckedAsync(item.Id, TestDatabase.Username, second, true);
        var connection = await test.Clients.GetConnectionAsync();
        string code = RewardStatCodes.ForChecklistItem(item.Id);
        await connection.ExecuteAsync("DROP INDEX IX_stat_occurrences_source");
        await connection.ExecuteAsync("DROP INDEX IX_stat_occurrences_checklist_item_day");
        await connection.ExecuteAsync("DELETE FROM checklist_item_occurrence_migration WHERE Id = 1");
        await connection.ExecuteAsync(
            "INSERT INTO stat_occurrences (Username, StatCode, LocalDate, SourceKind, SourceId) VALUES (?, ?, ?, ?, ?)",
            TestDatabase.Username, code, "2025-05-01", code, item.Id);
        await connection.ExecuteAsync(
            "DELETE FROM stat_occurrences WHERE Username = ? AND StatCode = ? AND LocalDate = ?",
            TestDatabase.Username, code, "2025-05-02");
        await connection.ExecuteAsync(
            "INSERT INTO stat_occurrences (Username, StatCode, LocalDate, SourceKind, SourceId) VALUES (?, ?, ?, ?, ?)",
            TestDatabase.Username, code, "2025-05-03", code, item.Id);
        await test.Clients.CloseConnectionAsync();

        connection = await test.Clients.GetConnectionAsync();
        foreach (string day in new[] { "2025-05-01", "2025-05-02" })
        {
            Assert.Equal(1, await connection.ExecuteScalarAsync<int>(
                "SELECT COUNT(*) FROM stat_occurrences WHERE Username = ? AND StatCode = ? AND LocalDate = ?",
                TestDatabase.Username, code, day));
            Assert.Equal(5, await connection.ExecuteScalarAsync<int>(
                "SELECT COALESCE(SUM(Points), 0) FROM point_events WHERE Username = ? AND StatCode = ? AND LocalDate = ?",
                TestDatabase.Username, code, day));
        }
        Assert.Equal(0, await connection.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM stat_occurrences WHERE Username = ? AND StatCode = ? AND LocalDate = ?",
            TestDatabase.Username, code, "2025-05-03"));
        Assert.Equal(0, await connection.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM point_events WHERE Username = ? AND StatCode = ? AND LocalDate = ?",
            TestDatabase.Username, code, "2025-05-03"));
    }

    [Fact]
    public async Task ExistingChecklistPromptSettingMigratesToEnabled()
    {
        await using var test = new TestDatabase();
        var options = new SQLiteConnectionString(test.DatabasePath,
            storeDateTimeAsTicks: false, key: TestDatabase.Password);
        using (var legacy = new SQLiteConnection(options))
        {
            legacy.Execute("CREATE TABLE lead_setup_settings (Username TEXT PRIMARY KEY, ExpiryEnabled INTEGER, ExpiryDays INTEGER, AutoArchiveNewLeads INTEGER, AutoArchiveDefaultDays INTEGER)");
            legacy.Execute("INSERT INTO lead_setup_settings (Username, ExpiryEnabled, ExpiryDays, AutoArchiveNewLeads, AutoArchiveDefaultDays) VALUES (?, 0, 30, 0, 30)",
                TestDatabase.Username);
        }
        var connection = await test.Clients.GetConnectionAsync();
        var row = await connection.FindAsync<LeadSetupSettings>(TestDatabase.Username);
        Assert.NotNull(row);
        Assert.True(row.AskPointsWhenCreatingChecklistItems);
        Assert.Equal(CalendarDefaultTabs.Leads, row.CalendarDefaultTab);
        Assert.Equal(CalendarDayChipLimit.Default, row.CalendarDayChipLimit);
    }

    [Fact]
    public async Task FreshDatabaseCreatesOperationalSchema()
    {
        await using var test = new TestDatabase();
        var connection = await test.Clients.GetConnectionAsync();
        Assert.True(File.Exists(test.DatabasePath));
        foreach (string table in new[] { "clients", "sales", "sale_types", "sale_type_links",
            "lead_color_labels", "client_categories", "reward_rules", "reward_rule_sets",
            "stat_occurrences" })
            Assert.Equal(1, await connection.ExecuteScalarAsync<int>(
                "SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = ?", table));
        Assert.Contains((await connection.GetTableInfoAsync("sale_types")),
            column => column.Name == nameof(SaleType.CommissionAmount));
        Assert.Equal(3, await connection.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM sqlite_master WHERE type = 'trigger' AND tbl_name = 'reward_rule_sets'"));
        Assert.False(await SQLiteConnectionSetup.CheckPasswordAsync(
            test.DatabasePath, "incorrect-test-password", readOnly: true));
        Assert.Contains((await connection.GetTableInfoAsync("lead_setup_settings")),
            column => column.Name == nameof(LeadSetupSettings.AskPointsWhenCreatingChecklistItems));
        Assert.Contains((await connection.GetTableInfoAsync("lead_setup_settings")),
            column => column.Name == nameof(LeadSetupSettings.CalendarDefaultTab));
        Assert.Contains((await connection.GetTableInfoAsync("lead_setup_settings")),
            column => column.Name == nameof(LeadSetupSettings.CalendarDayChipLimit));
        Assert.Contains((await connection.GetTableInfoAsync("sales")),
            column => column.Name == nameof(Sale.FollowUpDate));
    }

    [Fact]
    public async Task OldestClientSchemaMigratesToCurrentSchema()
    {
        await using var test = new TestDatabase();
        var options = new SQLiteConnectionString(test.DatabasePath,
            storeDateTimeAsTicks: false, key: TestDatabase.Password);
        using (var legacy = new SQLiteConnection(options))
        {
            legacy.Execute("CREATE TABLE clients (Id INTEGER PRIMARY KEY AUTOINCREMENT, Username TEXT, Name TEXT, PhoneNumber TEXT, ClientNumber TEXT, Notes TEXT, CreatedAt TEXT, UpdatedAt TEXT)");
            legacy.Execute("INSERT INTO clients (Username, Name, PhoneNumber, ClientNumber, Notes, CreatedAt, UpdatedAt) VALUES (?, ?, ?, ?, ?, ?, ?)",
                TestDatabase.Username, "First schema lead", "0500000000", "L-0",
                "From oldest schema", "2020-01-02 00:00:00", "2020-01-02 00:00:00");
        }
        var connection = await test.Clients.GetConnectionAsync();
        var lead = await connection.Table<Client>().FirstAsync();
        Assert.Equal("From oldest schema", lead.Notes);
        Assert.Equal(0, lead.CallAttemptCount);
        Assert.Contains(await connection.GetTableInfoAsync("clients"),
            column => column.Name == nameof(Client.MustCallSetAt));
        Assert.Contains(await connection.GetTableInfoAsync("clients"),
            column => column.Name == nameof(Client.AutoArchiveResetAt));
        Assert.Equal(1, await connection.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = 'sales'"));
        Assert.Equal(1, await connection.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = 'reward_rule_sets'"));
        await test.Clients.CloseConnectionAsync();
        connection = await test.Clients.GetConnectionAsync();
        Assert.Equal(1, await connection.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM clients"));
    }

    [Fact]
    public async Task LegacySaleTablesMigrateToCurrentSchemaAndKeepExistingTypeUnpriced()
    {
        await using var test = new TestDatabase();
        var options = new SQLiteConnectionString(test.DatabasePath,
            storeDateTimeAsTicks: false, key: TestDatabase.Password);
        using (var legacy = new SQLiteConnection(options))
        {
            legacy.Execute("CREATE TABLE clients (Id INTEGER PRIMARY KEY AUTOINCREMENT, Username TEXT, Name TEXT, PhoneNumber TEXT, ClientNumber TEXT)");
            legacy.Execute("INSERT INTO clients (Username, Name, PhoneNumber, ClientNumber) VALUES (?, ?, ?, ?)",
                TestDatabase.Username, "Legacy lead", "0500000000", "L-1");
            legacy.Execute("CREATE TABLE sales (Id INTEGER PRIMARY KEY AUTOINCREMENT, Username TEXT, Date TEXT, ClientNumber TEXT, ArchivedClientId INTEGER)");
            legacy.Execute("INSERT INTO sales (Username, Date, ClientNumber) VALUES (?, ?, ?)",
                TestDatabase.Username, "2025-05-02", "C-1");
            legacy.Execute("CREATE TABLE sale_types (Id INTEGER PRIMARY KEY AUTOINCREMENT, Username TEXT, Name TEXT, SortOrder INTEGER)");
            legacy.Execute("INSERT INTO sale_types (Username, Name, SortOrder) VALUES (?, ?, 0)",
                TestDatabase.Username, "Legacy type");
        }
        var connection = await test.Clients.GetConnectionAsync();
        var lead = await connection.Table<Client>().FirstAsync();
        var type = Assert.Single(await test.Sales.GetTypesAsync(TestDatabase.Username));
        Assert.Equal("Legacy lead", lead.Name);
        Assert.Null(type.CommissionAmount);
        Assert.Equal(SaleTypePaymentBasis.OnConnection, type.PaymentBasis);
        Assert.Contains(await connection.GetTableInfoAsync("clients"),
            column => column.Name == nameof(Client.MustCallSetAt));
        Assert.Contains(await connection.GetTableInfoAsync("sales"),
            column => column.Name == nameof(Sale.ConnectedDate));
        Assert.Null(Assert.Single(await test.Sales.GetMonthAsync(TestDatabase.Username, null))
            .Sale.FollowUpDate);
        Assert.Contains(await connection.GetTableInfoAsync("sale_types"),
            column => column.Name == nameof(SaleType.CommissionAmount));
        await test.Clients.CloseConnectionAsync();
        connection = await test.Clients.GetConnectionAsync();
        Assert.Single(await test.Sales.GetTypesAsync(TestDatabase.Username));
    }

    [Fact]
    public async Task LeadSaleTypeLabelCategoryAndPointRuleRoundTrip()
    {
        await using var test = new TestDatabase();
        var category = await test.Clients.AddCategoryAsync(TestDatabase.Username, "Retail");
        var labels = new LeadLabelService(test.Clients);
        var label = new LeadColorLabel { Username = TestDatabase.Username, Name = "Priority",
            FillColor = "#123456", FontColor = "#FFFFFF" };
        await labels.SaveAsync(label);
        var lead = new Client { Username = TestDatabase.Username, Name = "A lead",
            PhoneNumber = "0501111111", ClientNumber = "C-1", Title = "Deal",
            CategoryId = category.Id, LabelId = label.Id, ClosingChance = 75 };
        await test.Clients.SaveClientAsync(lead);
        var type = await test.Sales.AddTypeAsync(TestDatabase.Username, "TV", 125.50m,
            SaleTypePaymentBasis.OnSale);
        var sale = new Sale { Username = TestDatabase.Username, Name = lead.Name,
            ClientNumber = lead.ClientNumber, Date = new DateTime(2025, 4, 10) };
        await test.Sales.SaveAsync(sale, [type.Id], []);
        var rule = new RewardRule { Username = TestDatabase.Username, Purpose = "Test rule",
            StatCode = RewardStatCodes.CallAttempt, PointsPerUnit = 3 };
        var connection = await test.Clients.GetConnectionAsync();
        await connection.InsertAsync(rule);

        var loadedLead = await test.Clients.GetClientAsync(lead.Id);
        var loadedSale = await test.Sales.GetByIdAsync(TestDatabase.Username, sale.Id);
        var loadedType = Assert.Single(await test.Sales.GetTypesAsync(TestDatabase.Username));
        Assert.Equal(category.Id, loadedLead!.CategoryId);
        Assert.Equal(label.Id, loadedLead.LabelId);
        Assert.Equal("Retail", Assert.Single(await test.Clients.GetCategoriesAsync(TestDatabase.Username)).Name);
        Assert.Equal("Priority", Assert.Single(await labels.GetAsync(TestDatabase.Username)).Name);
        Assert.Contains(type.Id, loadedSale!.TypeIds);
        Assert.Equal(125.50m, loadedType.CommissionAmount);
        Assert.Equal(SaleTypePaymentBasis.OnSale, loadedType.PaymentBasis);
        Assert.Equal(3, (await connection.FindAsync<RewardRule>(rule.Id))!.PointsPerUnit);
    }
}
