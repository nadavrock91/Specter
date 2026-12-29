using System.Text.Json;
using Specter.Models;
using Specter.Services;

namespace Specter.Tests;

public sealed class RewardRuleSetPresentationTests
{
    [Fact]
    public void DifferencesClassifyAddedRemovedReweightedAndChangedSettings()
    {
        var oldSet = Set(
            Rule(1, RewardStatCodes.CallAttempt, 1),
            Rule(2, RewardStatCodes.CallAttempt, 2),
            Rule(3, RewardStatCodes.CallAttempt, 3),
            Rule(4, RewardStatCodes.CallAttempt, 4),
            Rule(5, RewardStatCodes.CallAttempt, 5));
        var changedTrigger = Rule(3, RewardStatCodes.CallAttempt, 3);
        changedTrigger.TriggerCode = RewardTriggerCodes.Checklist;
        var newSet = Set(
            Rule(2, RewardStatCodes.CallAttempt, 7),
            changedTrigger,
            Rule(4, RewardStatCodes.SaleMade, 4),
            Rule(5, RewardStatCodes.CallAttempt, 5),
            Rule(6, RewardStatCodes.CallAttempt, 6));

        var changes = RewardRuleSetPresentation.Differences(oldSet, newSet);
        Assert.Collection(changes,
            change => { Assert.Equal(RuleSetChangeKind.Reweighted, change.Kind);
                Assert.Equal(2, change.Before?.PointsPerUnit); Assert.Equal(7, change.After?.PointsPerUnit); },
            change => { Assert.Equal(RuleSetChangeKind.Changed, change.Kind);
                Assert.Equal(RewardTriggerCodes.Live, change.Before?.TriggerCode);
                Assert.Equal(RewardTriggerCodes.Checklist, change.After?.TriggerCode); },
            change => { Assert.Equal(RuleSetChangeKind.Changed, change.Kind);
                Assert.Equal(RewardStatCodes.CallAttempt, change.Before?.StatCode);
                Assert.Equal(RewardStatCodes.SaleMade, change.After?.StatCode); },
            change => { Assert.Equal(RuleSetChangeKind.Added, change.Kind); Assert.Equal(6, change.After?.Id); },
            change => { Assert.Equal(RuleSetChangeKind.Removed, change.Kind); Assert.Equal(1, change.Before?.Id); });
    }

    [Fact]
    public void UnnamedRuleUsesLocalizedTypeAndStatInsteadOfId()
    {
        var unnamed = Rule(3, RewardStatCodes.CallAttempt, 2);
        Assert.Equal("Points per unit: Call attempts",
            RewardRuleSetPresentation.RuleName(unnamed, AppStrings.RewardStatName));
        unnamed.Purpose = "  Call consistently  ";
        Assert.Equal("Call consistently",
            RewardRuleSetPresentation.RuleName(unnamed, AppStrings.RewardStatName));
    }

    private static RewardRuleSet Set(params RewardRule[] rules) => new()
    {
        RulesJson = JsonSerializer.Serialize(rules)
    };

    private static RewardRule Rule(int id, string stat, int points) => new()
    {
        Id = id, StatCode = stat, PointsPerUnit = points
    };
}
