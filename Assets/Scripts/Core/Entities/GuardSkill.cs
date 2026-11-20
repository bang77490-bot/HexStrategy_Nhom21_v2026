using HexStrategy.Core.Exceptions;

namespace HexStrategy.Core.Entities
{
    public sealed class GuardSkill : SkillBase
    {
        private readonly float _damageReduction;
        private readonly int _durationRounds;

        public GuardSkill(
            string skillId,
            int maxCooldown,
            int minRange,
            int maxRange,
            float damageReduction,
            int durationRounds)
            : base(skillId, SkillType.Guard, maxCooldown, minRange, maxRange)
        {
            if (damageReduction <= 0f || damageReduction >= 1f)
            {
                throw new InvalidLevelDataException(
                    $"GuardSkill '{skillId}' damageReduction must be in (0, 1), got {damageReduction}.");
            }

            if (durationRounds < 1)
            {
                throw new InvalidLevelDataException(
                    $"GuardSkill '{skillId}' durationRounds must be >= 1, got {durationRounds}.");
            }

            _damageReduction = damageReduction;
            _durationRounds = durationRounds;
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
                return new SkillPreview(SkillType.Guard, 0, 0, false, false, false, false, 0f);
            }

            return new SkillPreview(
                SkillType.Guard,
                0,
                0,
                false,
                false,
                false,
                false,
                _damageReduction);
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

            caster.ApplyBuff(new StatusBuff(BuffType.Guarding, _damageReduction, _durationRounds));
            TriggerCooldown();

            return new SkillExecutionResult(
                caster.Id,
                SkillId,
                SkillType.Guard,
                targetCoord,
                caster.Id,
                0,
                0,
                0,
                false,
                caster.Position,
                false,
                false);
        }
    }
}
