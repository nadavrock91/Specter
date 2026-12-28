using Specter.Models;
using Specter.Services;

namespace Specter.Tests;

public sealed class ArchiveFlowTests
{
    [Fact]
    public async Task SoldOutcomeTransitionsReconcileLinkedSaleStatsAndPointsThenRestoreLead()
    {
        await using var test = new TestDatabase();
        var lead = new Client { Username = TestDatabase.Username, Name = "Archived lead",
            Title = "Original title", PhoneNumber = "0502222222", ClientNumber = "C-2",
            Notes = "Keep these notes", ClosingChance = 82 };
        await test.Clients.SaveClientAsync(lead);
        var type = await test.Sales.AddTypeAsync(TestDatabase.Username, "TV", 90m);
        var conduct = await test.Sales.AddConductAsync(TestDatabase.Username, "Demo");
        var connection = await test.Clients.GetConnectionAsync();
        var soldRule = new RewardRule { Username = TestDatabase.Username,
            Purpose = "Sold points", StatCode = RewardStatCodes.ArchivedSold,
            PointsPerUnit = 7 };
        var notSoldRule = new RewardRule { Username = TestDatabase.Username,
            Purpose = "Not sold points", StatCode = RewardStatCodes.ArchivedNotSold,
            PointsPerUnit = 2 };
        await connection.InsertAsync(soldRule);
        await connection.InsertAsync(notSoldRule);

        await test.Clients.ArchiveLeadsAsync(
            [new ArchiveLeadChange(lead, false, ArchiveOutcomeValues.Sold, "Demo",
                [type.Id], [conduct.Id])]);
        var archived = await test.Clients.GetClientAsync(lead.Id);
        var firstSale = await test.Sales.GetArchivedAsync(TestDatabase.Username, lead.Id);
        Assert.True(archived!.IsArchived);
        Assert.Equal(ArchiveOutcomeValues.Sold, archived.ArchiveOutcome);
        Assert.Contains(type.Id, firstSale!.TypeIds);
        Assert.Contains(conduct.Id, firstSale.ConductIds);
        await AssertOutcomeAsync(connection, lead.Id, soldRule.Id, notSoldRule.Id,
            RewardStatCodes.ArchivedSold);

        await test.Clients.ChangeArchivedOutcomeAsync(TestDatabase.Username, lead.Id,
            ArchiveOutcomeValues.NotSold, keepLinkedSale: false);
        Assert.Null(await test.Sales.GetArchivedAsync(TestDatabase.Username, lead.Id));
        await AssertOutcomeAsync(connection, lead.Id, soldRule.Id, notSoldRule.Id,
            RewardStatCodes.ArchivedNotSold);

        await test.Clients.ChangeArchivedOutcomeAsync(TestDatabase.Username, lead.Id,
            ArchiveOutcomeValues.Sold, keepLinkedSale: false, [type.Id], [conduct.Id]);
        var secondSale = await test.Sales.GetArchivedAsync(TestDatabase.Username, lead.Id);
        Assert.NotNull(secondSale);
        Assert.NotEqual(firstSale.Sale.Id, secondSale.Sale.Id);
        Assert.Equal(1, (await test.Sales.GetMonthAsync(TestDatabase.Username, null))
            .Count(record => record.Sale.ArchivedClientId == lead.Id));
        await AssertOutcomeAsync(connection, lead.Id, soldRule.Id, notSoldRule.Id,
            RewardStatCodes.ArchivedSold);

        DateTime followUp = new(2025, 7, 10);
        await test.Clients.RestoreClientAsync(lead.Id, TestDatabase.Username, followUp);
        var restored = await test.Clients.GetClientAsync(lead.Id);
        Assert.False(restored!.IsArchived);
        Assert.Equal("Archived lead", restored.Name);
        Assert.Equal("Original title", restored.Title);
        Assert.Equal("Keep these notes", restored.Notes);
        Assert.Equal("0502222222", restored.PhoneNumber);
        Assert.Equal(82, restored.ClosingChance);
        Assert.Equal(followUp, restored.ScheduledDate);
    }

    [Fact]
    public async Task MustCallLeadsAreExcludedFromExpiryAndAutoArchiveReview()
    {
        await using var test = new TestDatabase();
        await test.InitializeLeadSettingsAsync(expiryEnabled: true, expiryDays: 1);
        DateTime today = new(2025, 6, 20);
        var connection = await test.Clients.GetConnectionAsync();
        var flagged = new Client { Username = TestDatabase.Username, Name = "Flagged",
            IsMustCall = true, MustCallSetAt = today.AddDays(-10),
            ScheduledDate = today.AddDays(-10), LastCalledDate = today.AddDays(-10),
            AutoArchiveEnabled = true, AutoArchiveDays = 1 };
        var ordinary = new Client { Username = TestDatabase.Username, Name = "Ordinary",
            ScheduledDate = today.AddDays(-10), LastCalledDate = today.AddDays(-10),
            AutoArchiveEnabled = true, AutoArchiveDays = 1 };
        await connection.InsertAsync(flagged);
        await connection.InsertAsync(ordinary);

        var due = await test.Clients.GetAutoArchiveDueLeadsAsync(TestDatabase.Username, today);
        Assert.DoesNotContain(due, lead => lead.Id == flagged.Id);
        Assert.Contains(due, lead => lead.Id == ordinary.Id);
        Assert.Equal(1, await test.Clients.ExpireOverdueLeadsAsync(TestDatabase.Username, today));
        Assert.False((await test.Clients.GetClientAsync(flagged.Id))!.IsExpired);
        Assert.True((await test.Clients.GetClientAsync(ordinary.Id))!.IsExpired);
    }

    private static async Task AssertOutcomeAsync(SQLite.ISQLiteAsyncConnection connection,
        int leadId, int soldRuleId, int notSoldRuleId, string expectedStat)
    {
        var occurrences = (await connection.Table<StatOccurrence>().ToListAsync())
            .Where(item => item.ClientId == leadId &&
                item.StatCode is RewardStatCodes.ArchivedSold or RewardStatCodes.ArchivedNotSold)
            .ToList();
        Assert.Equal(expectedStat, Assert.Single(occurrences).StatCode);
        var events = (await connection.Table<PointEvent>().ToListAsync())
            .Where(item => item.ClientId == leadId &&
                (item.RuleId == soldRuleId || item.RuleId == notSoldRuleId))
            .ToList();
        Assert.Equal(expectedStat == RewardStatCodes.ArchivedSold ? soldRuleId : notSoldRuleId,
            Assert.Single(events).RuleId);
    }
}
