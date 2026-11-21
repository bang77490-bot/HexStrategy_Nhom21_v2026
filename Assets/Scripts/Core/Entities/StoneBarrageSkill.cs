using HexStrategy.Core.Rules;

namespace HexStrategy.Core.Entities
{
    /// <summary>
    /// Player Tactical Skill 1 (Pháo Bắn Đá — Stone Barrage):
    /// Targets a hex within tactical range of the player army and unleashes heavy AoE stone bombardment
    /// dealing damage to all opposing units on the center tile and its surrounding ring.
    /// Does not alter battlefield terrain.
    /// </summary>
    public sealed class StoneBarrageSkill : TacticalAoESkillBase
    {
        public StoneBarrageSkill(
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
                SkillType.StoneBarrage,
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
