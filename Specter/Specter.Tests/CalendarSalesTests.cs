using Specter.Models;
using Specter.Services;

namespace Specter.Tests;

public sealed class CalendarSalesTests
{
    [Fact]
    public async Task FollowUpDateCanBeSetChangedAndCleared()
    {
        await using var test = new TestDatabase();
        var sale = new Sale { Username = TestDatabase.Username, Name = "A",
            ClientNumber = "C-1", Date = new DateTime(2025, 5, 1) };
        await test.Sales.SaveAsync(sale, [], []);
        var first = new DateTime(2025, 6, 2, 14, 30, 0);
        var second = new DateTime(2025, 6, 3, 9, 15, 0);
        await test.Sales.SetFollowUpDateAsync(TestDatabase.Username, sale.Id, first);
        Assert.Equal(first, (await test.Sales.GetByIdAsync(TestDatabase.Username, sale.Id))!.Sale.FollowUpDate);
        await test.Sales.SetFollowUpDateAsync(TestDatabase.Username, sale.Id, second);
        Assert.Equal(second, (await test.Sales.GetByIdAsync(TestDatabase.Username, sale.Id))!.Sale.FollowUpDate);
        await test.Sales.SetFollowUpDateAsync(TestDatabase.Username, sale.Id, null);
        Assert.Null((await test.Sales.GetByIdAsync(TestDatabase.Username, sale.Id))!.Sale.FollowUpDate);
    }

    [Fact]
    public async Task MarkingConnectedClearsFollowUpDate()
    {
        await using var test = new TestDatabase();
        var sale = new Sale { Username = TestDatabase.Username, Name = "A",
            ClientNumber = "C-1", Date = new DateTime(2025, 5, 1),
            FollowUpDate = new DateTime(2025, 6, 2, 14, 30, 0) };
        await test.Sales.SaveAsync(sale, [], []);
        await test.Sales.SetConnectedAsync(TestDatabase.Username, sale.Id, new DateTime(2025, 6, 2));
        Assert.Null((await test.Sales.GetByIdAsync(TestDatabase.Username, sale.Id))!.Sale.FollowUpDate);
        await test.Sales.SetFollowUpDateAsync(TestDatabase.Username, sale.Id,
            new DateTime(2025, 6, 3));
        Assert.Null((await test.Sales.GetByIdAsync(TestDatabase.Username, sale.Id))!.Sale.FollowUpDate);
    }

    [Fact]
    public async Task CalendarQueryUsesPendingFollowUpDayAndNoDateList()
    {
        await using var test = new TestDatabase();
        foreach (var (name, due) in new[]
        {
            ("Start", (DateTime?)new DateTime(2025, 6, 1, 23, 59, 0)),
            ("End", (DateTime?)new DateTime(2025, 6, 30, 0, 1, 0)),
            ("Outside", (DateTime?)new DateTime(2025, 7, 1)),
            ("No date", (DateTime?)null)
        })
            await test.Sales.SaveAsync(new Sale { Username = TestDatabase.Username,
                Name = name, ClientNumber = "C-1", Date = new DateTime(2025, 5, 1),
                FollowUpDate = due }, [], []);
        var end = (await test.Sales.GetMonthAsync(TestDatabase.Username, null))
            .Single(record => record.Sale.Name == "End").Sale;
        await test.Sales.SetConnectedAsync(TestDatabase.Username, end.Id, new DateTime(2025, 6, 30));
        var month = await test.Sales.GetCalendarSalesAsync(TestDatabase.Username,
            new DateTime(2025, 6, 1), new DateTime(2025, 6, 30));
        Assert.Equal(["Start"], month.Select(record => record.Sale.Name));
        var withoutDate = await test.Sales.GetCalendarSalesWithoutDateAsync(TestDatabase.Username);
        Assert.Equal(["No date"], withoutDate.Select(record => record.Sale.Name));
        Assert.Equal(2, await test.Sales.GetCalendarSalesWithDateCountAsync(TestDatabase.Username));
    }

    [Fact]
    public async Task BatchSavesFollowUpAndIgnoresItForConnectedRows()
    {
        await using var test = new TestDatabase();
        var type = await test.Sales.AddTypeAsync(TestDatabase.Username, "Type");
        var due = new DateTime(2025, 7, 2, 13, 45, 0);
        var entries = new[]
        {
            new SaleEntryDraft(TestDatabase.Username, "Pending", "C-1",
                new DateTime(2025, 5, 1), [type.Id], [], FollowUpDate: due),
            new SaleEntryDraft(TestDatabase.Username, "Connected", "C-2",
                new DateTime(2025, 5, 2), [type.Id], [], Connected: true,
                FollowUpDate: due)
        };
        var result = await test.Sales.SaveBatchAsync(entries, new DateTime(2025, 5, 1));
        Assert.All(result.Errors, error => Assert.Equal(SaleEntryError.None, error));
        var sales = await test.Sales.GetMonthAsync(TestDatabase.Username, null);
        Assert.Equal(due, sales.Single(record => record.Sale.Name == "Pending").Sale.FollowUpDate);
        Assert.Null(sales.Single(record => record.Sale.Name == "Connected").Sale.FollowUpDate);
    }

    [Fact]
    public async Task CalendarDefaultTabIsPerUserAndCommandsCanChangeIt()
    {
        await using var test = new TestDatabase();
        await test.InitializeLeadSettingsAsync(false);
        Assert.Equal(CalendarDefaultTabs.Leads,
            LeadSetupSettingsService.Current.CalendarDefaultTab);
        var commands = new SetupCommandsService(test.Clients, test.Points, TestDatabase.Username);
        const string text = "[{\"action\":\"set_calendar_default_tab\",\"tab\":\"sales_not_connected\"}]";
        var preview = await commands.PreviewAsync(text);
        Assert.True(preview.IsValid, string.Join("; ", preview.Errors));
        await commands.ApplyAsync(preview, text);
        var connection = await test.Clients.GetConnectionAsync();
        Assert.Equal(CalendarDefaultTabs.SalesNotConnected,
            (await connection.FindAsync<LeadSetupSettings>(TestDatabase.Username))!.CalendarDefaultTab);
        string reference = await commands.BuildReferenceAsync();
        Assert.Contains("set_calendar_default_tab", reference);
        Assert.Contains("calendar_default_tab: sales_not_connected", reference);
        await LeadSetupSettingsService.SaveFieldAsync(nameof(LeadSetupSettings.CalendarDefaultTab),
            CalendarDefaultTabs.Leads);
        Assert.Equal(CalendarDefaultTabs.Leads,
            (await connection.FindAsync<LeadSetupSettings>(TestDatabase.Username))!.CalendarDefaultTab);
    }
}
