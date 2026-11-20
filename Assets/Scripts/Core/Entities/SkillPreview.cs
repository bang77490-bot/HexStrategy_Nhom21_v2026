using HexStrategy.Core.Exceptions;

namespace HexStrategy.Core.Entities
{
    public readonly struct SkillPreview
    {
        private readonly SkillType _skillType;
        private readonly int _estimatedDamage;
        private readonly int _estimatedHeal;
        private readonly bool _causesCollision;
        private readonly bool _displacesTarget;
        private readonly bool _displacesFromDefensePoint;
        private readonly bool _displacesFromDefensiveTerrain;
        private readonly float _grantedDamageReduction;

        public SkillPreview(
            SkillType skillType,
            int estimatedDamage,
            int estimatedHeal,
            bool causesCollision,
            bool displacesTarget,
            bool displacesFromDefensePoint,
            bool displacesFromDefensiveTerrain,
            float grantedDamageReduction)
        {
            if (estimatedDamage < 0)
            {
                throw new InvalidMoveException($"Estimated skill damage cannot be negative: {estimatedDamage}.");
            }

            if (estimatedHeal < 0)
            {
                throw new InvalidMoveException($"Estimated skill heal cannot be negative: {estimatedHeal}.");
            }

            if (grantedDamageReduction < 0f || grantedDamageReduction >= 1f)
            {
                throw new InvalidMoveException(
                    $"Granted damage reduction must be in [0, 1), got {grantedDamageReduction}.");
            }

            _skillType = skillType;
            _estimatedDamage = estimatedDamage;
            _estimatedHeal = estimatedHeal;
            _causesCollision = causesCollision;
            _displacesTarget = displacesTarget;
            _displacesFromDefensePoint = displacesFromDefensePoint;
            _displacesFromDefensiveTerrain = displacesFromDefensiveTerrain;
            _grantedDamageReduction = grantedDamageReduction;
        }

        public SkillType SkillType => _skillType;
        public int EstimatedDamage => _estimatedDamage;
        public int EstimatedHeal => _estimatedHeal;
        public bool CausesCollision => _causesCollision;
        public bool DisplacesTarget => _displacesTarget;
        public bool DisplacesFromDefensePoint => _displacesFromDefensePoint;
        public bool DisplacesFromDefensiveTerrain => _displacesFromDefensiveTerrain;
        public float GrantedDamageReduction => _grantedDamageReduction;
    }
}
