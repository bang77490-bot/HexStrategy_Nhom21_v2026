namespace HexStrategy.Core.Entities
{
    public readonly struct SkillExecutionResult
    {
        private readonly string _casterId;
        private readonly string _skillId;
        private readonly SkillType _skillType;
        private readonly HexCoord _targetCoord;
        private readonly string _targetUnitId;
        private readonly int _skillDamage;
        private readonly int _collisionDamage;
        private readonly int _healAmount;
        private readonly bool _targetDisplaced;
        private readonly HexCoord _displacedTo;
        private readonly bool _bossPhaseChanged;
        private readonly bool _targetDefeated;

        public SkillExecutionResult(
            string casterId,
            string skillId,
            SkillType skillType,
            HexCoord targetCoord,
            string targetUnitId,
            int skillDamage,
            int collisionDamage,
            int healAmount,
            bool targetDisplaced,
            HexCoord displacedTo,
            bool bossPhaseChanged,
            bool targetDefeated)
        {
            _casterId = casterId;
            _skillId = skillId;
            _skillType = skillType;
            _targetCoord = targetCoord;
            _targetUnitId = targetUnitId;
            _skillDamage = skillDamage;
            _collisionDamage = collisionDamage;
            _healAmount = healAmount;
            _targetDisplaced = targetDisplaced;
            _displacedTo = displacedTo;
            _bossPhaseChanged = bossPhaseChanged;
            _targetDefeated = targetDefeated;
        }

        public string CasterId => _casterId;
        public string SkillId => _skillId;
        public SkillType SkillType => _skillType;
        public HexCoord TargetCoord => _targetCoord;
        public string TargetUnitId => _targetUnitId;
        public int SkillDamage => _skillDamage;
        public int CollisionDamage => _collisionDamage;
        public int HealAmount => _healAmount;
        public bool TargetDisplaced => _targetDisplaced;
        public HexCoord DisplacedTo => _displacedTo;
        public bool BossPhaseChanged => _bossPhaseChanged;
        public bool TargetDefeated => _targetDefeated;
    }
}
