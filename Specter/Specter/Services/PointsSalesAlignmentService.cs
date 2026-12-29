using System.Globalization;
using System.Text.Json.Serialization;
using Specter.Models;

namespace Specter.Services;

public sealed record PointsSalesAlignment(
    [property: JsonPropertyName("windows")] IReadOnlyList<PointsSalesWindow> Windows);

public sealed record PointsSalesWindow(
    [property: JsonPropertyName("days")] int Days,
    [property: JsonPropertyName("total_points")] long TotalPoints,
    [property: JsonPropertyName("sales_made")] int SalesMade,
    [property: JsonPropertyName("points_per_sale")] decimal? PointsPerSale,
    [property: JsonPropertyName("correlation")] double Correlation,
    [property: JsonPropertyName("correlation_band")] string CorrelationBand,
    [property: JsonPropertyName("working_days")] int WorkingDays,
    [property: JsonPropertyName("rules")] IReadOnlyList<PointsSalesRule> Rules);

public sealed record PointsSalesRule(
    [property: JsonPropertyName("rule_id")] int RuleId,
    [property: JsonPropertyName("purpose")] string Purpose,
    [property: JsonPropertyName("points")] long Points,
    [property: JsonPropertyName("share_percent")] decimal? SharePercent,
    [property: JsonPropertyName("correlation")] double Correlation,
    [property: JsonPropertyName("correlation_band")] string CorrelationBand,
    [property: JsonPropertyName("point_days")] int PointDays,
    [property: JsonPropertyName("status")] string Status);

public static class PointsSalesAlignmentStatus
{
    public const string Review = "review";
    public const string NotEnoughData = "not_enough_data";
    public const string None = "none";
}

public sealed class PointsSalesAlignmentService(ClientDatabaseService database, string username)
{
    public async Task<PointsSalesAlignment> GetAsync(DateTime? localToday = null)
    {
        var connection = await database.GetConnectionAsync();
        var rules = await database.Points.GetRulesAsync(database, username);
        var events = await connection.Table<PointEvent>()
            .Where(item => item.Username == username).ToListAsync();
        var calls = await connection.Table<StatOccurrence>()
            .Where(item => item.Username == username &&
                item.StatCode == RewardStatCodes.CallAttempt).ToListAsync();
        var sales = await connection.Table<Sale>()
            .Where(item => item.Username == username).ToListAsync();
        return Calculate(localToday ?? DateTime.Today, events, calls, sales, rules);
    }

    public static PointsSalesAlignment Calculate(DateTime localToday,
        IEnumerable<PointEvent> pointEvents, IEnumerable<StatOccurrence> loggedCalls,
        IEnumerable<Sale> sales, IEnumerable<RewardRule> rules)
    {
        DateTime today = localToday.Date;
        var allEvents = pointEvents.ToList();
        var allCalls = loggedCalls.Where(call => call.StatCode == RewardStatCodes.CallAttempt)
            .ToList();
        var allSales = sales.ToList();
        var currentRules = rules.Where(rule => !rule.IsDeleted)
            .OrderBy(rule => rule.SortOrder).ThenBy(rule => rule.Id).ToList();
        return new(new[] { 30, 90 }.Select(days => ForWindow(days, today, allEvents,
            allCalls, allSales, currentRules)).ToList());
    }

    private static PointsSalesWindow ForWindow(int days, DateTime today,
        IReadOnlyList<PointEvent> allEvents, IReadOnlyList<StatOccurrence> allCalls,
        IReadOnlyList<Sale> allSales, IReadOnlyList<RewardRule> rules)
    {
        DateTime start = today.AddDays(1 - days);
        string first = DateCode(start), last = DateCode(today);
        var events = allEvents.Where(item => InWindow(item.LocalDate, first, last)).ToList();
        var calls = allCalls.Where(item => InWindow(item.LocalDate, first, last)).ToList();
        var windowSales = allSales.Where(item => item.Date.Date >= start &&
            item.Date.Date <= today).ToList();
        var workingDates = events.Select(item => item.LocalDate)
            .Concat(calls.Select(item => item.LocalDate)).Distinct()
            .OrderBy(date => date, StringComparer.Ordinal).ToArray();
        var pointsByDay = events.GroupBy(item => item.LocalDate)
            .ToDictionary(group => group.Key, group => group.Sum(item => (long)item.Points));
        var salesByDay = windowSales.GroupBy(item => DateCode(item.Date))
            .ToDictionary(group => group.Key, group => group.Count());
        long totalPoints = events.Sum(item => (long)item.Points);
        int salesMade = windowSales.Count;
        double correlation = Correlation(workingDates.Select(date =>
            pointsByDay.GetValueOrDefault(date)).ToArray(), workingDates.Select(date =>
            salesByDay.GetValueOrDefault(date)).ToArray());
        var perRule = rules.Select(rule =>
        {
            var ruleEvents = events.Where(item => item.RuleId == rule.Id).ToList();
            var ruleByDay = ruleEvents.GroupBy(item => item.LocalDate)
                .ToDictionary(group => group.Key, group => group.Sum(item => (long)item.Points));
            long rulePoints = ruleEvents.Sum(item => (long)item.Points);
            int pointDays = ruleEvents.Where(item => item.Points != 0)
                .Select(item => item.LocalDate).Distinct().Count();
            double ruleCorrelation = Correlation(workingDates.Select(date =>
                ruleByDay.GetValueOrDefault(date)).ToArray(), workingDates.Select(date =>
                salesByDay.GetValueOrDefault(date)).ToArray());
            string status = RuleStatus(pointDays, ruleCorrelation);
            decimal? share = totalPoints == 0 ? null
                : Math.Round(100m * rulePoints / totalPoints, 1);
            return new PointsSalesRule(rule.Id, rule.Purpose, rulePoints, share,
                ruleCorrelation, CorrelationBand(ruleCorrelation), pointDays, status);
        }).ToList();
        decimal? pointsPerSale = salesMade == 0 ? null
            : Math.Round((decimal)totalPoints / salesMade, 2);
        return new(days, totalPoints, salesMade, pointsPerSale, correlation,
            CorrelationBand(correlation), workingDates.Length, perRule);
    }

    private static bool InWindow(string localDate, string first, string last) =>
        string.CompareOrdinal(localDate, first) >= 0 &&
        string.CompareOrdinal(localDate, last) <= 0;

    private static string DateCode(DateTime date) => date.Date.ToString("yyyy-MM-dd",
        CultureInfo.InvariantCulture);

    public static double Correlation(IReadOnlyList<long> points, IReadOnlyList<int> sales)
    {
        if (points.Count != sales.Count || points.Count < 2) return 0;
        double meanPoints = points.Average(item => (double)item);
        double meanSales = sales.Average(item => (double)item);
        double cross = 0, pointSquares = 0, saleSquares = 0;
        for (int index = 0; index < points.Count; index++)
        {
            double pointDelta = points[index] - meanPoints;
            double saleDelta = sales[index] - meanSales;
            cross += pointDelta * saleDelta;
            pointSquares += pointDelta * pointDelta;
            saleSquares += saleDelta * saleDelta;
        }
        if (pointSquares == 0 || saleSquares == 0) return 0;
        return Math.Round(Math.Clamp(cross / Math.Sqrt(pointSquares * saleSquares), -1, 1),
            2, MidpointRounding.AwayFromZero);
    }

    public static string CorrelationBand(double correlation) => correlation switch
    {
        < 0 => "negative",
        < 0.1 => "none",
        < 0.4 => "weak",
        < 0.7 => "moderate",
        _ => "strong"
    };

    public static string RuleStatus(int pointDays, double correlation) =>
        pointDays < 10 ? PointsSalesAlignmentStatus.NotEnoughData
            : correlation <= 0.1 ? PointsSalesAlignmentStatus.Review
            : PointsSalesAlignmentStatus.None;
}
