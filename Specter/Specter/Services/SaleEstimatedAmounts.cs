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
}
