using System;
using HexStrategy.Core.Exceptions;
using HexStrategy.Core.Interfaces;

namespace HexStrategy.Core.Entities
{
    public abstract class SkillBase : ISkill
    {
        private readonly string _skillId;
        private readonly SkillType _skillType;
        private readonly int _maxCooldown;
        private int _currentCooldown;
        private readonly int _minRange;
        private readonly int _maxRange;
        private readonly int _maxUsesPerBattle;
        private int _usesUsed;

        protected SkillBase(
            string skillId,
            SkillType skillType,
            int maxCooldown,
            int minRange,
            int maxRange,
            int maxUsesPerBattle = 0)
        {
            if (string.IsNullOrWhiteSpace(skillId))
            {
                throw new InvalidLevelDataException("SkillId cannot be null or empty.");
            }

            if (maxCooldown < 0)
            {
                throw new InvalidLevelDataException($"Skill '{skillId}' maxCooldown cannot be negative: {maxCooldown}.");
            }

            if (minRange < 0 || maxRange < minRange)
            {
                throw new InvalidLevelDataException(
                    $"Skill '{skillId}' range invariant violated: min={minRange}, max={maxRange}.");
            }

            if (maxUsesPerBattle < 0)
            {
                throw new InvalidLevelDataException(
                    $"Skill '{skillId}' maxUsesPerBattle cannot be negative: {maxUsesPerBattle}.");
            }

            _skillId = skillId;
            _skillType = skillType;
            _maxCooldown = maxCooldown;
            _currentCooldown = 0;
            _minRange = minRange;
            _maxRange = maxRange;
            _maxUsesPerBattle = maxUsesPerBattle;
            _usesUsed = 0;
        }

        public string SkillId => _skillId;
        public SkillType SkillType => _skillType;
        public int MaxCooldown => _maxCooldown;
        public int CurrentCooldown => _currentCooldown;
        public int MinRange => _minRange;
        public int MaxRange => _maxRange;
        public int MaxUsesPerBattle => _maxUsesPerBattle;
        public int UsesUsed => _usesUsed;
        public bool HasUsageLimit => _maxUsesPerBattle > 0;
        public int RemainingUses => _maxUsesPerBattle > 0 ? Math.Max(0, _maxUsesPerBattle - _usesUsed) : -1;
        public bool IsExhausted => _maxUsesPerBattle > 0 && _usesUsed >= _maxUsesPerBattle;
        public bool IsReady => _currentCooldown == 0 && !IsExhausted;
        public virtual bool EndsCasterTurn => true;

        public virtual bool CanExecute(BattleSession session, Unit caster, HexCoord targetCoord)
        {
            if (caster == null)
            {
                return false;
            }

            return CanExecuteFromPosition(session, caster, caster.Position, targetCoord);
        }

        public virtual bool CanExecuteFromPosition(
            BattleSession session,
            Unit caster,
            HexCoord castPos,
            HexCoord targetCoord)
        {
            if (session == null || caster == null || !caster.IsAlive || caster.HasActed || !IsReady)
            {
                return false;
            }

            if (!session.Grid.IsInBounds(castPos) || !session.Grid.IsInBounds(targetCoord))
            {
                return false;
            }

            int distance = castPos.DistanceTo(targetCoord);
            return distance >= _minRange && distance <= _maxRange;
        }

        public abstract SkillPreview PreviewEffect(
            BattleSession session,
            Unit caster,
            HexCoord castPos,
            HexCoord targetCoord);

        public abstract SkillExecutionResult Execute(
            BattleSession session,
            Unit caster,
            HexCoord targetCoord);

        public void TickCooldown()
        {
            _currentCooldown = Math.Max(0, _currentCooldown - 1);
        }

        public void RestoreCooldown(int cooldown)
        {
            RestoreState(cooldown, _usesUsed);
        }

        public void RestoreState(int cooldown, int usesUsed)
        {
            if (cooldown < 0 || cooldown > _maxCooldown)
            {
                throw new SaveCorruptedException(
                    $"Skill '{_skillId}' cooldown {cooldown} is outside valid range [0, {_maxCooldown}].");
            }

            if (usesUsed < 0 || (_maxUsesPerBattle > 0 && usesUsed > _maxUsesPerBattle))
            {
                throw new SaveCorruptedException(
                    $"Skill '{_skillId}' usesUsed {usesUsed} is outside valid range [0, {(_maxUsesPerBattle > 0 ? _maxUsesPerBattle : int.MaxValue)}].");
            }

            _currentCooldown = cooldown;
            _usesUsed = usesUsed;
        }

        protected void ConsumeUseAndTriggerCooldown()
        {
            _usesUsed++;
            _currentCooldown = _maxCooldown;
        }
    }
}
