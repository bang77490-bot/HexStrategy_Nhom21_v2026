using HexStrategy.Core.Exceptions;

namespace HexStrategy.Core.Entities
{
    /// <summary>
    /// SwordUnit Skill 2 (Tăng sát thương đánh ngay trong lượt): Applies a same-turn AttackBoost StatusBuff
    /// without ending the caster's turn so SwordUnit can immediately attack with bonus damage in the same turn.
    /// The buff is consumed after the next attack or cleanly cleared at the end of the turn.
    /// </summary>
    public sealed class AttackBuffSkill : SkillBase
    {
        private readonly float _attackBonusMultiplier;
        private readonly int _durationRounds;

        public AttackBuffSkill(
            string skillId,
            int maxCooldown,
            int minRange,
            int maxRange,
            float attackBonusMultiplier,
            int durationRounds,
            int maxUsesPerBattle = 0)
            : base(skillId, SkillType.AttackBuff, maxCooldown, minRange, maxRange, maxUsesPerBattle)
        {
            if (attackBonusMultiplier <= 0f)
            {
                throw new InvalidLevelDataException(
                    $"AttackBuffSkill '{skillId}' attackBonusMultiplier must be > 0, got {attackBonusMultiplier}.");
            }

            if (durationRounds < 1)
            {
                throw new InvalidLevelDataException(
                    $"AttackBuffSkill '{skillId}' durationRounds must be >= 1, got {durationRounds}.");
            }

            _attackBonusMultiplier = attackBonusMultiplier;
            _durationRounds = durationRounds;
        }

        public override bool EndsCasterTurn => false;

        public override bool CanExecuteFromPosition(
            BattleSession session,
            Unit caster,
            HexCoord castPos,
            HexCoord targetCoord)
        {
            if (!base.CanExecuteFromPosition(session, caster, castPos, targetCoord))
            {
                return false;
            }

            return targetCoord == castPos;
        }

        public override SkillPreview PreviewEffect(
            BattleSession session,
            Unit caster,
            HexCoord castPos,
            HexCoord targetCoord)
        {
            if (!CanExecuteFromPosition(session, caster, castPos, targetCoord))
            {
                return new SkillPreview(SkillType.AttackBuff);
            }

            return new SkillPreview(
                SkillType.AttackBuff,
                affectedTargetsCount: 1,
                grantedAttackBonusMultiplier: _attackBonusMultiplier,
                durationRounds: _durationRounds);
        }

        public override SkillExecutionResult Execute(
            BattleSession session,
            Unit caster,
            HexCoord targetCoord)
        {
            if (!CanExecute(session, caster, targetCoord))
            {
                throw new InvalidMoveException(
                    $"Unit '{caster?.Id}' cannot execute {SkillId} at {targetCoord}.");
            }

            caster.ApplyBuff(new StatusBuff(
                BuffType.AttackBoost,
                damageReduction: 0f,
                remainingRounds: _durationRounds,
                defenseBonus: 0,
                attackBonusMultiplier: _attackBonusMultiplier,
                consumeOnAttack: true));
            ConsumeUseAndTriggerCooldown();

            return new SkillExecutionResult(
                caster.Id,
                SkillId,
                SkillType.AttackBuff,
                targetCoord,
                caster.Id,
                skillDamage: 0,
                collisionDamage: 0,
                healAmount: 0,
                targetDisplaced: false,
                displacedTo: caster.Position,
                bossPhaseChanged: false,
                targetDefeated: false);
        }
    }
}
