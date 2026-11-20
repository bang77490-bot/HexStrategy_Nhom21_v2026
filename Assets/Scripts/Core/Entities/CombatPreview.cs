using HexStrategy.Core.Exceptions;

namespace HexStrategy.Core.Entities
{
    public readonly struct CombatPreview
    {
        private readonly int _expectedDamage;
        private readonly int _expectedCounterDamage;
        private readonly TriangleRelation _triangleRelation;
        private readonly bool _isFlanking;
        private readonly bool _hasHillAttackBonus;
        private readonly bool _willTriggerCounter;
        private readonly bool _isLethal;

        public CombatPreview(
            int expectedDamage,
            int expectedCounterDamage,
            TriangleRelation triangleRelation,
            bool isFlanking,
            bool hasHillAttackBonus,
            bool willTriggerCounter,
            bool isLethal)
        {
            if (expectedDamage < 0)
            {
                throw new InvalidMoveException($"Expected damage cannot be negative, got {expectedDamage}.");
            }

            if (expectedCounterDamage < 0)
            {
                throw new InvalidMoveException($"Expected counter damage cannot be negative, got {expectedCounterDamage}.");
            }

            if (!willTriggerCounter && expectedCounterDamage != 0)
            {
                throw new InvalidMoveException("Expected counter damage must be 0 when counterattack does not trigger.");
            }

            _expectedDamage = expectedDamage;
            _expectedCounterDamage = expectedCounterDamage;
            _triangleRelation = triangleRelation;
            _isFlanking = isFlanking;
            _hasHillAttackBonus = hasHillAttackBonus;
            _willTriggerCounter = willTriggerCounter;
            _isLethal = isLethal;
        }

        public int ExpectedDamage => _expectedDamage;
        public int ExpectedCounterDamage => _expectedCounterDamage;
        public TriangleRelation TriangleRelation => _triangleRelation;
        public bool IsFlanking => _isFlanking;
        public bool HasHillAttackBonus => _hasHillAttackBonus;
        public bool WillTriggerCounter => _willTriggerCounter;
        public bool IsLethal => _isLethal;

        public int NetDamageTrade()
        {
            return _expectedDamage - _expectedCounterDamage;
        }
    }
}
