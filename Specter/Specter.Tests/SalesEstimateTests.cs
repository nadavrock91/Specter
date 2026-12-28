using Specter.Models;
using Specter.Services;

namespace Specter.Tests;

public sealed class SalesEstimateTests
{
    private static readonly SaleType OnSale = new() { Id = 1, Name = "Sale", CommissionAmount = 10m,
        PaymentBasis = SaleTypePaymentBasis.OnSale };
    private static readonly SaleType OnConnection = new() { Id = 2, Name = "Connection",
        CommissionAmount = 20m, PaymentBasis = SaleTypePaymentBasis.OnConnection };
    private static readonly SaleType Unpriced = new() { Id = 3, Name = "Unpriced",
        PaymentBasis = SaleTypePaymentBasis.OnSale };
    private static readonly SaleType[] Types = [OnSale, OnConnection, Unpriced];
    private static readonly Dictionary<int, SaleType> TypeMap = Types.ToDictionary(type => type.Id);

    [Fact]
    public void PerSaleAmountCombinesTypesAndSeparatesEarnedFromPending()
    {
        var pending = Record(new DateTime(2025, 5, 10), null, 1, 2, 3);
        var summary = SaleEstimatedAmounts.Summarize(pending, TypeMap);
        Assert.Equal(30m, summary.Total);
        Assert.Equal(10m, summary.Earned);
        Assert.Equal(20m, summary.Pending);
        Assert.True(summary.HasEarned);
        Assert.True(summary.HasPending);

        var connected = Record(new DateTime(2025, 5, 10), new DateTime(2025, 6, 1), 1, 2);
        Assert.Equal(30m, SaleEstimatedAmounts.Summarize(connected, TypeMap).Earned);
        Assert.Equal(0m, SaleEstimatedAmounts.Summarize(connected, TypeMap).Pending);
        Assert.False(SaleEstimatedAmounts.Summarize(Record(new DateTime(2025, 5, 1), null, 3),
            TypeMap).HasAmount);
        Assert.False(SaleEstimatedAmounts.Summarize(Record(new DateTime(2025, 5, 1), null),
            TypeMap).HasAmount);
    }

    [Fact]
    public void MonthEarnedUsesEachBasisDateAndPendingIncludesAllMonths()
    {
        DateTime may = new(2025, 5, 1);
        SaleRecord[] sales =
        [
            Record(new DateTime(2025, 5, 3), new DateTime(2025, 6, 2), 1),
            Record(new DateTime(2025, 4, 25), new DateTime(2025, 5, 5), 2),
            Record(new DateTime(2025, 1, 1), null, 2),
            Record(new DateTime(2025, 4, 30), null, 1),
            Record(new DateTime(2025, 5, 30), new DateTime(2025, 6, 1), 2),
            Record(new DateTime(2025, 5, 12), null, 3)
        ];
        var month = SaleEstimatedAmounts.ForMonth(may, sales, Types);
        Assert.Equal(30m, month.Earned);
        Assert.Equal(20m, month.Pending);
        Assert.Equal((1, 0), (month.Types[0].EarnedCount, month.Types[0].PendingCount));
        Assert.Equal((1, 1), (month.Types[1].EarnedCount, month.Types[1].PendingCount));
        Assert.DoesNotContain(month.Types, total => total.Type.Id == Unpriced.Id);
    }

    private static SaleRecord Record(DateTime saleDate, DateTime? connectedDate,
        params int[] typeIds) => new(new Sale
    {
        Date = saleDate,
        ConnectedDate = connectedDate,
        StatusCode = connectedDate.HasValue ? SaleStatusValues.Connected : SaleStatusValues.NotConnected
    }, typeIds, []);
}
