namespace HexStrategy.Core.Entities
{
    public readonly struct CombatResolution
    {
        private readonly string _attackerId;
        private readonly string _targetId;
        private readonly int _primaryDamage;
        private readonly int _counterDamage;
        private readonly bool _isFlanking;
        private readonly bool _bossPhaseChanged;
        private readonly string _bossPhaseChangedUnitId;
        private readonly bool _targetDefeated;
        private readonly bool _attackerDefeated;
        private readonly bool _counterTriggered;

        public CombatResolution(
            string attackerId,
            string targetId,
            int primaryDamage,
            int counterDamage,
            bool isFlanking,
            bool bossPhaseChanged,
            string bossPhaseChangedUnitId,
            bool targetDefeated,
            bool attackerDefeated,
            bool counterTriggered = false)
        {
            _attackerId = attackerId;
            _targetId = targetId;
            _primaryDamage = primaryDamage;
            _counterDamage = counterDamage;
            _isFlanking = isFlanking;
            _bossPhaseChanged = bossPhaseChanged;
            _bossPhaseChangedUnitId = bossPhaseChangedUnitId;
            _targetDefeated = targetDefeated;
            _attackerDefeated = attackerDefeated;
            _counterTriggered = counterTriggered || counterDamage > 0;
        }

        public string AttackerId => _attackerId;
        public string TargetId => _targetId;
        public int PrimaryDamage => _primaryDamage;
        public int CounterDamage => _counterDamage;
        public bool IsFlanking => _isFlanking;
        public bool BossPhaseChanged => _bossPhaseChanged;
        public string BossPhaseChangedUnitId => _bossPhaseChangedUnitId;
        public bool TargetDefeated => _targetDefeated;
        public bool AttackerDefeated => _attackerDefeated;
        public bool CounterTriggered => _counterTriggered;
    }
}
