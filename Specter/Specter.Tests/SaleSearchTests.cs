using Specter.Models;
using Specter.Services;

namespace Specter.Tests;

public sealed class SaleSearchTests
{
    private static readonly IReadOnlyDictionary<int, string> Types =
        new Dictionary<int, string> { [1] = "Internet" };
    private static readonly IReadOnlyDictionary<int, string> Conducts =
        new Dictionary<int, string> { [2] = "Follow up" };

    private static SaleRecord Record(int? leadId = 7) => new(new Sale
    {
        Name = "Maya", ClientNumber = "C-482", ArchivedClientId = leadId
    }, [1], [2]);

    private static IReadOnlyDictionary<int, Client> Leads(string phone = "050-123 4567") =>
        new Dictionary<int, Client> { [7] = new Client
        {
            Id = 7, PhoneNumber = phone, Title = "Renewal",
            Notes = "Call after lunch"
        } };

    [Theory]
    [InlineData("050-123 4567")]
    [InlineData("0501234567")]
    [InlineData("501234567")]
    [InlineData("+972501234567")]
    [InlineData("  050 123-4567  ")]
    public void LinkedLeadPhoneMatchesCommonFormats(string query)
    {
        Assert.True(SaleSearch.Matches(Record(), query, Types, Conducts, Leads()));
        Assert.True(SaleSearch.Matches(Record(), query, Types, Conducts,
            Leads("+972-50-123 4567")));
    }

    [Fact]
    public void SaleClientNumberContainingPhoneMatchesWithoutLinkedLead()
    {
        var record = new SaleRecord(new Sale
        {
            ClientNumber = "050-123 4567"
        }, [], []);
        Assert.True(SaleSearch.Matches(record, "+972501234567", Types, Conducts,
            new Dictionary<int, Client>()));
    }

    [Theory]
    [InlineData("renewal")]
    [InlineData("AFTER LUNCH")]
    public void LinkedLeadTitleAndNotesMatchRegardlessOfCase(string query)
    {
        Assert.True(SaleSearch.Matches(Record(), query, Types, Conducts, Leads()));
    }

    [Fact]
    public void ExistingSaleFieldsAndTypeAndConductStillMatch()
    {
        foreach (string query in new[] { " maya ", "c-482", "internet", "FOLLOW UP" })
            Assert.True(SaleSearch.Matches(Record(null), query, Types, Conducts, Leads()));
    }

    [Fact]
    public void UnrelatedTextAndUnlinkedLeadDetailsDoNotMatch()
    {
        Assert.False(SaleSearch.Matches(Record(), "unrelated", Types, Conducts, Leads()));
        Assert.False(SaleSearch.Matches(Record(null), "renewal", Types, Conducts, Leads()));
        Assert.False(SaleSearch.Matches(Record(null), "501234567", Types, Conducts, Leads()));
    }
}
