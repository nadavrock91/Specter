using System.Text.Json;
using SQLite;

namespace Specter.Models;

[Table("reward_rule_sets")]
public sealed class RewardRuleSet
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }
    [Indexed]
    public string Username { get; set; } = "";
    public int Number { get; set; }
    public string ActiveFromLocalDate { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; }
    public string RulesJson { get; set; } = "[]";

    public IReadOnlyList<RewardRule> Rules =>
        JsonSerializer.Deserialize<List<RewardRule>>(RulesJson) ?? [];
}
