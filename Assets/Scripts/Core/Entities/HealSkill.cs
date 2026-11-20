using System;
using HexStrategy.Core.Exceptions;

namespace HexStrategy.Core.Entities
{
    public sealed class HealSkill : SkillBase
    {
        private readonly int _healAmount;

        public HealSkill(
            string skillId,
            int maxCooldown,
            int minRange,
            int maxRange,
            int healAmount)
            : base(skillId, SkillType.Heal, maxCooldown, minRange, maxRange)
        {
            if (healAmount <= 0)
            {
                throw new InvalidLevelDataException(
                    $"HealSkill '{skillId}' healAmount must be > 0, got {healAmount}.");
            }

            _healAmount = healAmount;
        }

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

            Unit target = ResolveAllyTarget(session, caster, castPos, targetCoord);
            return target != null && target.IsAlive && target.CurrentHp < target.MaxHp;
        }

        public override SkillPreview PreviewEffect(
            BattleSession session,
            Unit caster,
            HexCoord castPos,
            HexCoord targetCoord)
        {
            if (!CanExecuteFromPosition(session, caster, castPos, targetCoord))
            {
                return new SkillPreview(SkillType.Heal, 0, 0, false, false, false, false, 0f);
            }

            Unit target = ResolveAllyTarget(session, caster, castPos, targetCoord);
            int actualHeal = Math.Min(target.MaxHp - target.CurrentHp, _healAmount);

            return new SkillPreview(
                SkillType.Heal,
                0,
                actualHeal,
                false,
                false,
                false,
                false,
                0f);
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

            Unit target = ResolveAllyTarget(session, caster, caster.Position, targetCoord);
            int healed = target.Heal(_healAmount);
            TriggerCooldown();

            return new SkillExecutionResult(
                caster.Id,
                SkillId,
                SkillType.Heal,
                targetCoord,
                target.Id,
                0,
                0,
                healed,
                false,
                target.Position,
                false,
                false);
        }

        private static Unit ResolveAllyTarget(BattleSession session, Unit caster, HexCoord castPos, HexCoord targetCoord)
        {
            if (targetCoord == castPos)
            {
                return caster;
            }

            Unit occupant = session.Grid.GetTile(targetCoord).Occupant;
            if (occupant == null || occupant.Faction != caster.Faction)
            {
                return null;
            }

            // If caster virtually moved away from caster.Position, that tile no longer contains caster
            if (castPos != caster.Position && targetCoord == caster.Position && ReferenceEquals(occupant, caster))
            {
                return null;
            }

            return occupant;
        }
    }
}
