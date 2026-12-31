using Specter.Models;
using Specter.Services;

namespace Specter.Tests;

public sealed class CalendarChipCapTests
{
    [Fact]
    public void FewerThanLimitShowsEverythingWithoutMoreChip()
    {
        var slice = CalendarChipCap.Apply(new[] { "A", "B" }, 4);
        Assert.Equal(["A", "B"], slice.Visible);
        Assert.Equal(0, slice.HiddenCount);
    }

    [Fact]
    public void ExactlyAtLimitShowsNoMoreChip()
    {
        var slice = CalendarChipCap.Apply(new[] { "A", "B", "C", "D" }, 4);
        Assert.Equal(["A", "B", "C", "D"], slice.Visible);
        Assert.Equal(0, slice.HiddenCount);
    }

    [Fact]
    public void OverLimitPreservesOrderAndCountsHiddenItems()
    {
        var slice = CalendarChipCap.Apply(new[] { "A", "B", "C", "D", "E", "F" }, 4);
        Assert.Equal(["A", "B", "C", "D"], slice.Visible);
        Assert.Equal(2, slice.HiddenCount);
    }

    [Fact]
    public void LabelFilterRunsBeforeCap()
    {
        var leads = new[]
        {
            new Client { Name = "A", LabelId = 1 },
            new Client { Name = "B", LabelId = 2 },
            new Client { Name = "C", LabelId = 1 },
            new Client { Name = "D", LabelId = 1 }
        };
        var filtered = leads.Where(lead => lead.LabelId == 1).ToArray();
        var slice = CalendarChipCap.Apply(filtered, 2);
        Assert.Equal(["A", "C"], slice.Visible.Select(lead => lead.Name));
        Assert.Equal(1, slice.HiddenCount);
    }

    [Fact]
    public void SameCapWorksForSaleRecords()
    {
        var sales = Enumerable.Range(1, 5).Select(id =>
            new SaleRecord(new Sale { Id = id }, [], [])).ToArray();
        var slice = CalendarChipCap.Apply(sales, 4);
        Assert.Equal([1, 2, 3, 4], slice.Visible.Select(record => record.Sale.Id));
        Assert.Equal(1, slice.HiddenCount);
    }

    [Fact]
    public async Task CommandsSetPerUserLimitAndRejectValuesOutsideOneToTwenty()
    {
        await using var test = new TestDatabase();
        await test.InitializeLeadSettingsAsync(false);
        var commands = new SetupCommandsService(test.Clients, test.Points, TestDatabase.Username);
        foreach (int limit in new[] { 1, 20, 4 })
        {
            string text = "[{\"action\":\"set_calendar_day_chip_limit\",\"limit\":" + limit + "}]";
            var preview = await commands.PreviewAsync(text);
            Assert.True(preview.IsValid, string.Join("; ", preview.Errors));
            await commands.ApplyAsync(preview, text);
            var connection = await test.Clients.GetConnectionAsync();
            Assert.Equal(limit, (await connection.FindAsync<LeadSetupSettings>(TestDatabase.Username))!
                .CalendarDayChipLimit);
            string reference = await commands.BuildReferenceAsync();
            Assert.Contains("set_calendar_day_chip_limit", reference);
            Assert.Contains("calendar_day_chip_limit: " + limit, reference);
        }
        foreach (int invalid in new[] { 0, 21 })
        {
            var preview = await commands.PreviewAsync(
                "[{\"action\":\"set_calendar_day_chip_limit\",\"limit\":" + invalid + "}]");
            Assert.False(preview.IsValid);
        }
    }
}
