using Specter.Models;
using Specter.Services;

namespace Specter.Tests;

public sealed class SaleLlmExchangeTests
{
    private static readonly SaleType[] Types = [new() { Id = 3, Name = "TV" }];
    private static readonly SaleConduct[] Conducts = [new() { Id = 7, Name = "Follow up" }];

    [Fact]
    public void ValidJsonMatchesNamesIgnoringCaseAndSurroundingSpaces()
    {
        const string json = """
            [{"name":"First","client_number":"C-1","date":"2025-05-02",
              "sale_types":[" tv "],"conducts":[" FOLLOW UP "],
              "connected":true,"connected_date":"2025-06-03"}]
            """;
        Assert.True(SaleLlmExchange.TryParse(json, Types, Conducts, out var rows));
        var row = Assert.Single(rows);
        Assert.Equal(new DateTime(2025, 5, 2), row.Date);
        Assert.Equal(new DateTime(2025, 6, 3), row.ConnectedDate);
        Assert.Equal([3], row.TypeIds);
        Assert.Equal([7], row.ConductIds);
        Assert.Empty(row.Issues);
    }

    [Fact]
    public void UnknownNamesStayOnRowAsIssues()
    {
        const string json = """
            [{"name":"First","client_number":"C-1","date":"2025-05-02",
              "sale_types":["Unknown type"],"conducts":["Unknown conduct"],
              "connected":false,"connected_date":""}]
            """;
        Assert.True(SaleLlmExchange.TryParse(json, Types, Conducts, out var rows));
        var row = Assert.Single(rows);
        Assert.Empty(row.TypeIds);
        Assert.Empty(row.ConductIds);
        Assert.Contains(row.Issues, issue => issue.Kind == SaleImportIssueKind.UnknownSaleType &&
            issue.Value == "Unknown type");
        Assert.Contains(row.Issues, issue => issue.Kind == SaleImportIssueKind.UnknownConduct &&
            issue.Value == "Unknown conduct");
    }

    [Theory]
    [InlineData("", SaleImportIssueKind.MissingDate)]
    [InlineData("2025-02-30", SaleImportIssueKind.InvalidDate)]
    public void MissingOrInvalidDateKeepsRowMarked(string date, SaleImportIssueKind issue)
    {
        string json = "[{\"name\":\"First\",\"client_number\":\"C-1\",\"date\":\"" + date +
            "\",\"sale_types\":[\"TV\"],\"conducts\":[],\"connected\":false,\"connected_date\":\"\"}]";
        Assert.True(SaleLlmExchange.TryParse(json, Types, Conducts, out var rows));
        var row = Assert.Single(rows);
        Assert.Null(row.Date);
        Assert.Contains(row.Issues, item => item.Kind == issue);
    }

    [Theory]
    [InlineData("")]
    [InlineData("2025-02-30")]
    public void ConnectedWithoutUsableDateDefaultsToSaleDateAndRemainsMarked(string connectedDate)
    {
        string json = "[{\"name\":\"First\",\"client_number\":\"C-1\",\"date\":\"2025-05-02\"," +
            "\"sale_types\":[\"TV\"],\"conducts\":[],\"connected\":true,\"connected_date\":\"" +
            connectedDate + "\"}]";
        Assert.True(SaleLlmExchange.TryParse(json, Types, Conducts, out var rows));
        var row = Assert.Single(rows);
        Assert.Equal(row.Date, row.ConnectedDate);
        Assert.Contains(row.Issues, issue => issue.Kind == SaleImportIssueKind.ConnectedDateDefaulted);
    }

    [Theory]
    [InlineData("[{ bad json")]
    [InlineData("{\"name\":\"not an array\"}")]
    [InlineData("[{\"sale_types\":\"TV\"}]")]
    public void InvalidJsonAddsNoRows(string json)
    {
        Assert.False(SaleLlmExchange.TryParse(json, Types, Conducts, out var rows));
        Assert.Empty(rows);
    }

    [Fact]
    public void PromptUsesRealNamesAndFixedJsonKeys()
    {
        string prompt = SaleLlmExchange.BuildPrompt(Types, Conducts, new DateTime(2025, 5, 2),
            new("Instruction", "Format", "Types", "Conducts", "Example",
                "Example customer", "0000000000", "Notes"));
        Assert.Contains("TV", prompt);
        Assert.Contains("Follow up", prompt);
        Assert.Contains("client_number", prompt);
        Assert.Contains("connected_date", prompt);
        Assert.Contains("2025-05-02", prompt);
    }
}
