using Specter.Models;

namespace Specter.Services;

public sealed record ArchivePredictionSummary(int Decided, int Sold,
    int TruePositives, int FalsePositives, int TrueNegatives, int FalseNegatives)
{
    public int Correct => TruePositives + TrueNegatives;
}

public static class ArchivePredictionStats
{
    public static bool IsDecided(Client client)
    {
        string outcome = AppStrings.NormalizeArchiveOutcome(client.ArchiveOutcome);
        return outcome != ArchiveOutcomeValues.AutoNoContact &&
            outcome != ArchiveOutcomeValues.Unknown;
    }

    public static bool IsPredictedSale(Client client) => client.ClosingChance >= 50;

    public static bool IsSold(Client client) => AppStrings.IsSoldArchiveOutcome(client.ArchiveOutcome);

    public static ArchivePredictionSummary Summarize(IEnumerable<Client> clients)
    {
        var decided = clients.Where(IsDecided).ToList();
        int truePositives = decided.Count(client => IsPredictedSale(client) && IsSold(client));
        int falsePositives = decided.Count(client => IsPredictedSale(client) && !IsSold(client));
        int trueNegatives = decided.Count(client => !IsPredictedSale(client) && !IsSold(client));
        int falseNegatives = decided.Count(client => !IsPredictedSale(client) && IsSold(client));
        return new ArchivePredictionSummary(decided.Count, decided.Count(IsSold),
            truePositives, falsePositives, trueNegatives, falseNegatives);
    }
}
