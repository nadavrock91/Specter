using Specter.Models;

namespace Specter.Services;

public readonly record struct SaleEstimatedContribution(int TypeId, decimal Amount,
    DateTime? EarnedDate)
{
    public bool IsPending => !EarnedDate.HasValue;
}

public readonly record struct SaleEstimatedSummary(decimal Earned, decimal Pending,
    bool HasEarned, bool HasPending)
{
    public decimal Total => Earned + Pending;
    public bool HasAmount => HasEarned || HasPending;
}

public sealed record SaleEstimatedTypeTotal(SaleType Type, int EarnedCount, int PendingCount,
    decimal Earned, decimal Pending);

public sealed record SaleEstimatedMonthSummary(IReadOnlyList<SaleEstimatedTypeTotal> Types,
    decimal Earned, decimal Pending);

public static class SaleEstimatedAmounts
{
    public static List<SaleEstimatedContribution> GetContributions(SaleRecord record,
        IReadOnlyDictionary<int, SaleType> types)
    {
        var sale = record.Sale;
        bool connected = sale.StatusCode == SaleStatusValues.Connected &&
            sale.ConnectedDate.HasValue;
        var contributions = new List<SaleEstimatedContribution>();
        foreach (int typeId in record.TypeIds.Distinct())
        {
            if (!types.TryGetValue(typeId, out var type) || !type.CommissionAmount.HasValue)
                continue;
            DateTime? earnedDate = type.PaymentBasis == SaleTypePaymentBasis.OnSale
                ? sale.Date : connected ? sale.ConnectedDate : null;
            contributions.Add(new SaleEstimatedContribution(typeId,
                type.CommissionAmount.Value, earnedDate));
        }
        return contributions;
    }

    public static SaleEstimatedSummary Summarize(SaleRecord record,
        IReadOnlyDictionary<int, SaleType> types)
    {
        decimal earned = 0, pending = 0;
        bool hasEarned = false, hasPending = false;
        foreach (var contribution in GetContributions(record, types))
        {
            if (contribution.IsPending)
            {
                pending += contribution.Amount;
                hasPending = true;
            }
            else
            {
                earned += contribution.Amount;
                hasEarned = true;
            }
        }
        return new SaleEstimatedSummary(earned, pending, hasEarned, hasPending);
    }

    public static SaleEstimatedMonthSummary ForMonth(DateTime month,
        IReadOnlyList<SaleRecord> sales, IReadOnlyList<SaleType> saleTypes)
    {
        var pricedTypes = saleTypes.Where(type => type.CommissionAmount.HasValue).ToList();
        var typeMap = saleTypes.ToDictionary(type => type.Id);
        var counts = pricedTypes.ToDictionary(type => type.Id, _ => (Earned: 0, Pending: 0));
        DateTime end = month.AddMonths(1);
        foreach (var record in sales)
        foreach (var contribution in GetContributions(record, typeMap))
        {
            var count = counts[contribution.TypeId];
            if (contribution.IsPending)
                count.Pending++;
            else if (contribution.EarnedDate >= month && contribution.EarnedDate < end)
                count.Earned++;
            counts[contribution.TypeId] = count;
        }
        var totals = pricedTypes.Select(type =>
        {
            var (earnedCount, pendingCount) = counts[type.Id];
            decimal amount = type.CommissionAmount!.Value;
            return new SaleEstimatedTypeTotal(type, earnedCount, pendingCount,
                amount * earnedCount, amount * pendingCount);
        }).ToList();
        return new SaleEstimatedMonthSummary(totals, totals.Sum(x => x.Earned),
            totals.Sum(x => x.Pending));
    }
}
