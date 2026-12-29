using Specter.Models;
using Specter.Services;

namespace Specter.Tests;

public sealed class BatchSalesTests
{
    [Fact]
    public async Task InvalidRowRejectsWholeBatchWithoutSalesOrPoints()
    {
        await using var test = new TestDatabase();
        var type = await test.Sales.AddTypeAsync(TestDatabase.Username, "Type");
        var month = new DateTime(2025, 5, 1);
        var result = await test.Sales.SaveBatchAsync(
        [Entry("Valid", new DateTime(2025, 5, 3), type.Id),
            Entry(" ", new DateTime(2025, 5, 4), type.Id)], month);

        Assert.Equal([SaleEntryError.None, SaleEntryError.NameRequired], result.Errors);
        Assert.Empty(result.SaleIds);
        Assert.Empty(await test.Sales.GetMonthAsync(TestDatabase.Username, null));
        var connection = await test.Clients.GetConnectionAsync();
        Assert.Empty(await connection.Table<StatOccurrence>().ToListAsync());
        Assert.Empty(await connection.Table<PointEvent>().ToListAsync());
    }

    [Fact]
    public async Task OutsideSelectedMonthRejectsWholeBatch()
    {
        await using var test = new TestDatabase();
        var type = await test.Sales.AddTypeAsync(TestDatabase.Username, "Type");
        var result = await test.Sales.SaveBatchAsync(
        [Entry("In month", new DateTime(2025, 5, 31), type.Id),
            Entry("Out of month", new DateTime(2025, 6, 1), type.Id)],
            new DateTime(2025, 5, 1));

        Assert.Equal([SaleEntryError.None, SaleEntryError.OutsideSelectedMonth], result.Errors);
        Assert.Empty(result.SaleIds);
        Assert.Empty(await test.Sales.GetMonthAsync(TestDatabase.Username, null));
    }

    [Fact]
    public async Task DatabaseFailureRollsBackEarlierSalesAndTheirPoints()
    {
        await using var test = new TestDatabase();
        var type = await test.Sales.AddTypeAsync(TestDatabase.Username, "Type");
        var connection = await test.Clients.GetConnectionAsync();
        await connection.InsertAsync(new RewardRule { Username = TestDatabase.Username,
            Purpose = "Sale points", StatCode = RewardStatCodes.SaleMade, PointsPerUnit = 3 });
        await connection.ExecuteAsync("CREATE TRIGGER AbortSecondSale BEFORE INSERT ON sales " +
            "WHEN NEW.Name = 'Second' BEGIN SELECT RAISE(ABORT, 'test failure'); END");

        await Assert.ThrowsAnyAsync<Exception>(() => test.Sales.SaveBatchAsync(
            [Entry("First", new DateTime(2025, 5, 2), type.Id),
                Entry("Second", new DateTime(2025, 5, 3), type.Id)],
            new DateTime(2025, 5, 1)));

        Assert.Empty(await test.Sales.GetMonthAsync(TestDatabase.Username, null));
        Assert.Empty(await connection.Table<StatOccurrence>().ToListAsync());
        Assert.Empty(await connection.Table<PointEvent>().ToListAsync());
    }

    [Fact]
    public async Task ImportedRowsAcrossMonthsKeepTheirOwnSaleAndConnectionDates()
    {
        await using var test = new TestDatabase();
        var type = await test.Sales.AddTypeAsync(TestDatabase.Username, "Type");
        var result = await test.Sales.SaveBatchAsync(
        [Entry("May", new DateTime(2025, 5, 2), type.Id),
            Entry("March", new DateTime(2025, 3, 31), type.Id,
                connectedDate: new DateTime(2025, 4, 2)) with { LimitToSelectedMonth = false }],
            new DateTime(2025, 5, 1));

        Assert.All(result.Errors, error => Assert.Equal(SaleEntryError.None, error));
        Assert.Equal(2, result.SaleIds.Count);
        var sales = await test.Sales.GetMonthAsync(TestDatabase.Username, null);
        Assert.Equal(new DateTime(2025, 3, 31), sales.Single(s => s.Sale.Name == "March").Sale.Date);
        Assert.Equal(new DateTime(2025, 4, 2), sales.Single(s => s.Sale.Name == "March").Sale.ConnectedDate);
        var connection = await test.Clients.GetConnectionAsync();
        var occurrences = await connection.Table<StatOccurrence>().ToListAsync();
        Assert.Contains(occurrences, item => item.StatCode == RewardStatCodes.SaleMade &&
            item.LocalDate == "2025-03-31");
        Assert.Contains(occurrences, item => item.StatCode == RewardStatCodes.SaleConnected &&
            item.LocalDate == "2025-04-02");
        Assert.Contains(occurrences, item => item.StatCode == RewardStatCodes.SaleMade &&
            item.LocalDate == "2025-05-02");
    }

    [Fact]
    public async Task BatchDatesStatsAndPointsByEachSaleAndConnectionDate()
    {
        await using var test = new TestDatabase();
        var type = await test.Sales.AddTypeAsync(TestDatabase.Username, "Type");
        var conduct = await test.Sales.AddConductAsync(TestDatabase.Username, "Conduct");
        var connection = await test.Clients.GetConnectionAsync();
        foreach (string code in new[] { RewardStatCodes.SaleMade,
            RewardStatCodes.ForSaleType(type.Id), RewardStatCodes.SaleConnected,
            RewardStatCodes.ForConnectedSaleType(type.Id) })
            await connection.InsertAsync(new RewardRule { Username = TestDatabase.Username,
                Purpose = code, StatCode = code, PointsPerUnit = 2 });

        var result = await test.Sales.SaveBatchAsync(
        [Entry("First", new DateTime(2025, 5, 2), type.Id, conduct.Id,
            new DateTime(2025, 6, 3)),
            Entry("Second", new DateTime(2025, 5, 30), type.Id, conduct.Id)],
            new DateTime(2025, 5, 1));

        Assert.All(result.Errors, error => Assert.Equal(SaleEntryError.None, error));
        Assert.Equal(2, result.SaleIds.Count);
        var sales = await test.Sales.GetMonthAsync(TestDatabase.Username, new DateTime(2025, 5, 1));
        Assert.Equal(2, sales.Count);
        Assert.All(sales, sale => { Assert.Contains(type.Id, sale.TypeIds);
            Assert.Contains(conduct.Id, sale.ConductIds); });
        var occurrences = await connection.Table<StatOccurrence>().ToListAsync();
        var events = await connection.Table<PointEvent>().ToListAsync();
        Assert.Equal(2, occurrences.Count(x => x.StatCode == RewardStatCodes.SaleMade));
        Assert.Equal(2, occurrences.Count(x => x.StatCode == RewardStatCodes.ForSaleType(type.Id)));
        Assert.Equal("2025-05-02", occurrences.Single(x => x.StatCode == RewardStatCodes.SaleMade &&
            x.SourceId == sales.Single(s => s.Sale.Name == "First").Sale.Id).LocalDate);
        Assert.Equal("2025-05-30", occurrences.Single(x => x.StatCode == RewardStatCodes.SaleMade &&
            x.SourceId == sales.Single(s => s.Sale.Name == "Second").Sale.Id).LocalDate);
        Assert.Equal("2025-06-03", occurrences.Single(x => x.StatCode == RewardStatCodes.SaleConnected).LocalDate);
        Assert.Equal("2025-06-03", occurrences.Single(x =>
            x.StatCode == RewardStatCodes.ForConnectedSaleType(type.Id)).LocalDate);
        Assert.Equal(6, events.Count);
        Assert.All(events, point => Assert.Equal(2, point.Points));
        Assert.Equal(4, events.Count(x => x.LocalDate.StartsWith("2025-05", StringComparison.Ordinal)));
        Assert.Equal(2, events.Count(x => x.LocalDate == "2025-06-03"));
    }

    private static SaleEntryDraft Entry(string name, DateTime date, int typeId,
        int? conductId = null, DateTime? connectedDate = null) => new(
            TestDatabase.Username, name, "C-1", date, [typeId],
            conductId.HasValue ? [conductId.Value] : [], connectedDate.HasValue, connectedDate);
}
