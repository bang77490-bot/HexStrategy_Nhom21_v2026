using HexStrategy.Core.Exceptions;

namespace HexStrategy.Core.Entities
{
    public readonly struct SkillPreview
    {
        private readonly SkillType _skillType;
        private readonly int _estimatedDamage;
        private readonly int _estimatedHeal;
        private readonly int _affectedTargetsCount;
        private readonly float _grantedDamageReduction;
        private readonly int _grantedDefenseBonus;
        private readonly float _grantedAttackBonusMultiplier;
        private readonly int _retreatDistance;
        private readonly int _durationRounds;
        private readonly int _grantedBlockHits;
        private readonly int _appliedMovePointsPenalty;

        public SkillPreview(
            SkillType skillType,
            int estimatedDamage = 0,
            int estimatedHeal = 0,
            int affectedTargetsCount = 0,
            float grantedDamageReduction = 0f,
            int grantedDefenseBonus = 0,
            float grantedAttackBonusMultiplier = 0f,
            int retreatDistance = 0,
            int durationRounds = 0,
            int grantedBlockHits = 0,
            int appliedMovePointsPenalty = 0)
        {
            if (estimatedDamage < 0)
            {
                throw new InvalidMoveException($"Estimated skill damage cannot be negative: {estimatedDamage}.");
            }

            if (estimatedHeal < 0)
            {
                throw new InvalidMoveException($"Estimated skill heal cannot be negative: {estimatedHeal}.");
            }

            if (affectedTargetsCount < 0)
            {
                throw new InvalidMoveException($"Affected targets count cannot be negative: {affectedTargetsCount}.");
            }

            if (grantedDamageReduction < 0f || grantedDamageReduction > 1f)
            {
                throw new InvalidMoveException(
                    $"Granted damage reduction must be in [0, 1], got {grantedDamageReduction}.");
            }

            if (grantedDefenseBonus < 0 ||
                grantedAttackBonusMultiplier < 0f ||
                retreatDistance < 0 ||
                durationRounds < 0 ||
                grantedBlockHits < 0 ||
                appliedMovePointsPenalty < 0)
            {
                throw new InvalidMoveException("Granted skill preview values cannot be negative.");
            }

            _skillType = skillType;
            _estimatedDamage = estimatedDamage;
            _estimatedHeal = estimatedHeal;
            _affectedTargetsCount = affectedTargetsCount;
            _grantedDamageReduction = grantedDamageReduction;
            _grantedDefenseBonus = grantedDefenseBonus;
            _grantedAttackBonusMultiplier = grantedAttackBonusMultiplier;
            _retreatDistance = retreatDistance;
            _durationRounds = durationRounds;
            _grantedBlockHits = grantedBlockHits;
            _appliedMovePointsPenalty = appliedMovePointsPenalty;
        }

        public SkillType SkillType => _skillType;
        public int EstimatedDamage => _estimatedDamage;
        public int EstimatedHeal => _estimatedHeal;
        public int AffectedTargetsCount => _affectedTargetsCount;
        public float GrantedDamageReduction => _grantedDamageReduction;
        public int GrantedDefenseBonus => _grantedDefenseBonus;
        public float GrantedAttackBonusMultiplier => _grantedAttackBonusMultiplier;
        public int RetreatDistance => _retreatDistance;
        public int DurationRounds => _durationRounds;
        public int GrantedBlockHits => _grantedBlockHits;
        public int AppliedMovePointsPenalty => _appliedMovePointsPenalty;
        public bool GrantsDamageImmunity => _grantedBlockHits > 0 || _grantedDamageReduction >= 1f;
    }
}
