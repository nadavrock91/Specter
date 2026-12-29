using Specter.Models;

namespace Specter.Services;

public enum RuleSetChangeKind { Added, Removed, Reweighted, Changed }

public sealed record RuleSetChange(RuleSetChangeKind Kind,
    RewardRule? Before, RewardRule? After);

public static class RewardRuleSetPresentation
{
    public static IReadOnlyList<RuleSetChange> Differences(
        RewardRuleSet? before, RewardRuleSet after)
    {
        var oldRules = (before?.Rules ?? []).ToDictionary(rule => rule.Id);
        var newRules = after.Rules.ToDictionary(rule => rule.Id);
        var changes = new List<RuleSetChange>();
        foreach (var rule in after.Rules)
        {
            if (!oldRules.TryGetValue(rule.Id, out var old))
                changes.Add(new(RuleSetChangeKind.Added, null, rule));
            else if (!SameRule(old, rule))
                changes.Add(new(SameSettings(old, rule)
                    ? RuleSetChangeKind.Reweighted : RuleSetChangeKind.Changed, old, rule));
        }
        foreach (var rule in before?.Rules ?? [])
            if (!newRules.ContainsKey(rule.Id))
                changes.Add(new(RuleSetChangeKind.Removed, rule, null));
        return changes;
    }

    public static string RuleName(RewardRule rule, Func<string, string> statName)
    {
        if (!string.IsNullOrWhiteSpace(rule.Purpose)) return rule.Purpose.Trim();
        string stat = statName(rule.StatCode);
        if (rule.RuleType == RewardRuleTypes.Ratio)
            stat += " / " + statName(rule.DenominatorStatCode);
        return AppStrings.RuleSetFallbackName(AppStrings.RewardTypeName(rule.RuleType), stat);
    }

    private static bool SameRule(RewardRule before, RewardRule after) =>
        SameSettings(before, after) && SameWeights(before, after);

    private static bool SameSettings(RewardRule before, RewardRule after) =>
        before.RuleType == after.RuleType &&
        before.TriggerCode == after.TriggerCode &&
        before.StatCode == after.StatCode &&
        before.DenominatorStatCode == after.DenominatorStatCode &&
        before.ChecklistSection == after.ChecklistSection &&
        before.IsEnabled == after.IsEnabled &&
        before.IsDeleted == after.IsDeleted &&
        before.SortOrder == after.SortOrder &&
        before.Purpose == after.Purpose;

    private static bool SameWeights(RewardRule before, RewardRule after) =>
        before.PointsPerUnit == after.PointsPerUnit &&
        before.Percentage == after.Percentage &&
        before.PointsPerPercentagePoint == after.PointsPerPercentagePoint &&
        before.MinimumPercentage == after.MinimumPercentage &&
        before.MaximumPercentage == after.MaximumPercentage &&
        before.FlatBonus == after.FlatBonus &&
        before.TargetCount == after.TargetCount &&
        before.TargetPercentage == after.TargetPercentage &&
        before.GoalPoints == after.GoalPoints;
}
