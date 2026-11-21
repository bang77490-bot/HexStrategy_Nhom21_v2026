using HexStrategy.Core.Rules;

namespace HexStrategy.Core.Entities
{
    /// <summary>
    /// Player Tactical Skill 2 (Mưa Tên Lửa — Fire Arrow Volley):
    /// Targets a hex within extended tactical range of the player army and rains fire arrows
    /// dealing AoE combat damage to all opposing units in the target area.
    /// Does not alter battlefield terrain.
    /// </summary>
    public sealed class FireArrowVolleySkill : TacticalAoESkillBase
    {
        public FireArrowVolleySkill(
            string skillId,
            int maxCooldown,
            int minRange,
            int maxRange,
            int baseDamage,
            int aoeRadius,
            RuleEngine ruleEngine,
            int maxUsesPerBattle = 0)
            : base(
                skillId,
                SkillType.FireArrowVolley,
                maxCooldown,
                minRange,
                maxRange,
                baseDamage,
                aoeRadius,
                ruleEngine,
                maxUsesPerBattle)
        {
        }
    }
}
