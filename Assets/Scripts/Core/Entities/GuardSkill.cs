using System.Collections.Generic;
using HexStrategy.Core.Exceptions;

namespace HexStrategy.Core.Entities
{
    /// <summary>
    /// ShieldUnit Skill 2 (Khiên Chắn Đồng Đội): Grants a 1-hit damage block shield (absorbs the next
    /// incoming damage hit to 0 damage, then expires) to the caster and every alive allied unit
    /// standing within 1 hex ring (6 adjacent hexes).
    /// </summary>
    public sealed class GuardSkill : SkillBase
    {
        private readonly int _aoeRadius;
        private readonly float _damageReduction;
        private readonly int _durationRounds;
        private readonly int _blockHits;

        public GuardSkill(
            string skillId,
            int maxCooldown,
            int minRange,
            int maxRange,
            int aoeRadius,
            float damageReduction,
            int durationRounds,
            int maxUsesPerBattle = 0,
            int blockHits = 1)
            : base(skillId, SkillType.Guard, maxCooldown, minRange, maxRange, maxUsesPerBattle)
        {
            if (aoeRadius < 1)
            {
                throw new InvalidLevelDataException(
                    $"GuardSkill '{skillId}' aoeRadius must be >= 1, got {aoeRadius}.");
            }

            if (damageReduction <= 0f || damageReduction > 1f)
            {
                throw new InvalidLevelDataException(
                    $"GuardSkill '{skillId}' damageReduction must be in (0, 1], got {damageReduction}.");
            }

            if (durationRounds < 0)
            {
                throw new InvalidLevelDataException(
                    $"GuardSkill '{skillId}' durationRounds cannot be negative, got {durationRounds}.");
            }

            if (blockHits < 0 || (blockHits == 0 && durationRounds < 1))
            {
                throw new InvalidLevelDataException(
                    $"GuardSkill '{skillId}' must specify blockHits >= 1 or durationRounds >= 1 (got blockHits={blockHits}, durationRounds={durationRounds}).");
            }

            _aoeRadius = aoeRadius;
            _damageReduction = damageReduction;
            _durationRounds = durationRounds;
            _blockHits = blockHits;
        }

        public int AoeRadius => _aoeRadius;
        public int BlockHits => _blockHits;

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
                return new SkillPreview(SkillType.Guard);
            }

            List<Unit> recipients = CollectProtectedAllies(session, caster, castPos);
            return new SkillPreview(
                SkillType.Guard,
                affectedTargetsCount: recipients.Count,
                grantedDamageReduction: _damageReduction,
                durationRounds: _durationRounds,
                grantedBlockHits: _blockHits);
        }

        public override SkillExecutionResult Execute(
            BattleSession session,
            Unit caster,
            HexCoord targetCoord)
        {
            if (!CanExecute(session, caster, targetCoord))
            {
                throw new InvalidMoveException(
                    $"Unit '{caster?.Id}' cannot execute {SkillId} on target {targetCoord}.");
            }

            List<Unit> recipients = CollectProtectedAllies(session, caster, caster.Position);
            BuffType buffType = (_blockHits > 0 || _damageReduction >= 1f)
                ? BuffType.DamageImmunity
                : BuffType.Guarding;
            for (int i = 0; i < recipients.Count; i++)
            {
                recipients[i].ApplyBuff(new StatusBuff(
                    buffType,
                    _damageReduction,
                    _durationRounds,
                    defenseBonus: 0,
                    attackBonusMultiplier: 0f,
                    consumeOnAttack: false,
                    remainingBlocks: _blockHits));
            }

            ConsumeUseAndTriggerCooldown();

            return new SkillExecutionResult(
                caster.Id,
                SkillId,
                SkillType.Guard,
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

        private List<Unit> CollectProtectedAllies(BattleSession session, Unit caster, HexCoord castPos)
        {
            var recipients = new List<Unit> { caster };
            IReadOnlyList<Unit> allies = session.GetAliveUnits(caster.Faction);
            for (int i = 0; i < allies.Count; i++)
            {
                Unit ally = allies[i];
                if (ReferenceEquals(ally, caster) || !ally.IsAlive)
                {
                    continue;
                }

                int dist = castPos.DistanceTo(ally.Position);
                if (dist >= 1 && dist <= _aoeRadius)
                {
                    recipients.Add(ally);
                }
            }

            return recipients;
        }
    }
}
