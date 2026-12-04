using System;
using System.Collections.Generic;
using HexStrategy.Core.Exceptions;

namespace HexStrategy.Core.Entities
{
    public readonly struct BattleMetricsSnapshot
    {
        private readonly int _enemyKills;
        private readonly int _flankCount;

        public BattleMetricsSnapshot(int enemyKills, int flankCount)
        {
            if (enemyKills < 0 || flankCount < 0)
            {
                throw new SaveCorruptedException("BattleMetricsSnapshot values cannot be negative.");
            }

            _enemyKills = enemyKills;
            _flankCount = flankCount;
        }

        public int EnemyKills => _enemyKills;
        public int FlankCount => _flankCount;
    }

    public readonly struct SkillStateSnapshot
    {
        private readonly string _skillId;
        private readonly int _currentCooldown;
        private readonly int _usesUsed;

        public SkillStateSnapshot(string skillId, int currentCooldown, int usesUsed = 0)
        {
            if (string.IsNullOrWhiteSpace(skillId))
            {
                throw new SaveCorruptedException("SkillStateSnapshot skillId cannot be null or empty.");
            }

            if (currentCooldown < 0)
            {
                throw new SaveCorruptedException(
                    $"SkillStateSnapshot currentCooldown cannot be negative for '{skillId}': {currentCooldown}.");
            }

            if (usesUsed < 0)
            {
                throw new SaveCorruptedException(
                    $"SkillStateSnapshot usesUsed cannot be negative for '{skillId}': {usesUsed}.");
            }

            _skillId = skillId;
            _currentCooldown = currentCooldown;
            _usesUsed = usesUsed;
        }

        public string SkillId => _skillId;
        public int CurrentCooldown => _currentCooldown;
        public int UsesUsed => _usesUsed;
    }

    public readonly struct BuffStateSnapshot
    {
        private readonly BuffType _buffType;
        private readonly float _damageReduction;
        private readonly int _defenseBonus;
        private readonly float _attackBonusMultiplier;
        private readonly int _remainingRounds;
        private readonly bool _consumeOnAttack;
        private readonly int _remainingBlocks;
        private readonly int _movePointsPenalty;
        private readonly bool _pendingNextTurn;

        public BuffStateSnapshot(
            BuffType buffType,
            float damageReduction,
            int remainingRounds,
            int defenseBonus = 0,
            float attackBonusMultiplier = 0f,
            bool consumeOnAttack = false,
            int remainingBlocks = 0,
            int movePointsPenalty = 0,
            bool pendingNextTurn = false)
        {
            if (damageReduction < 0f || damageReduction > 1f)
            {
                throw new SaveCorruptedException(
                    $"BuffStateSnapshot damageReduction must be in [0, 1], got {damageReduction}.");
            }

            if (remainingRounds < 0)
            {
                throw new SaveCorruptedException(
                    $"BuffStateSnapshot remainingRounds cannot be negative: {remainingRounds}.");
            }

            if (defenseBonus < 0)
            {
                throw new SaveCorruptedException(
                    $"BuffStateSnapshot defenseBonus cannot be negative: {defenseBonus}.");
            }

            if (attackBonusMultiplier < 0f)
            {
                throw new SaveCorruptedException(
                    $"BuffStateSnapshot attackBonusMultiplier cannot be negative: {attackBonusMultiplier}.");
            }

            if (remainingBlocks < 0)
            {
                throw new SaveCorruptedException(
                    $"BuffStateSnapshot remainingBlocks cannot be negative: {remainingBlocks}.");
            }

            if (movePointsPenalty < 0)
            {
                throw new SaveCorruptedException(
                    $"BuffStateSnapshot movePointsPenalty cannot be negative: {movePointsPenalty}.");
            }

            _buffType = buffType;
            _damageReduction = damageReduction;
            _defenseBonus = defenseBonus;
            _attackBonusMultiplier = attackBonusMultiplier;
            _remainingRounds = remainingRounds;
            _consumeOnAttack = consumeOnAttack;
            _remainingBlocks = remainingBlocks;
            _movePointsPenalty = movePointsPenalty;
            _pendingNextTurn = pendingNextTurn;
        }

        public BuffType BuffType => _buffType;
        public float DamageReduction => _damageReduction;
        public int DefenseBonus => _defenseBonus;
        public float AttackBonusMultiplier => _attackBonusMultiplier;
        public int RemainingRounds => _remainingRounds;
        public bool ConsumeOnAttack => _consumeOnAttack;
        public int RemainingBlocks => _remainingBlocks;
        public int MovePointsPenalty => _movePointsPenalty;
        public bool PendingNextTurn => _pendingNextTurn;
    }

    public sealed class UnitSnapshot
    {
        private readonly string _instanceId;
        private readonly Faction _faction;
        private readonly UnitClass _unitClass;
        private readonly AIType? _aiType;
        private readonly HexCoord _position;
        private readonly int _maxHp;
        private readonly int _currentHp;
        private readonly int _atk;
        private readonly int _def;
        private readonly int _movePoints;
        private readonly int _remainingMovePoints;
        private readonly bool _hasMoved;
        private readonly bool _hasActed;
        private readonly bool _isEnragedPhase;
        private readonly List<SkillStateSnapshot> _skillStates;
        private readonly List<BuffStateSnapshot> _activeBuffs;

        public UnitSnapshot(
            string instanceId,
            Faction faction,
            UnitClass unitClass,
            AIType? aiType,
            HexCoord position,
            int maxHp,
            int currentHp,
            int atk,
            int def,
            int movePoints,
            int remainingMovePoints,
            bool hasMoved,
            bool hasActed,
            bool isEnragedPhase,
            IReadOnlyList<SkillStateSnapshot> skillStates,
            IReadOnlyList<BuffStateSnapshot> activeBuffs)
        {
            if (string.IsNullOrWhiteSpace(instanceId))
            {
                throw new SaveCorruptedException("UnitSnapshot instanceId cannot be null or empty.");
            }

            if (faction == Faction.Enemy && !aiType.HasValue)
            {
                throw new SaveCorruptedException($"Enemy unit '{instanceId}' snapshot is missing aiType.");
            }

            if (maxHp <= 0)
            {
                throw new SaveCorruptedException($"Unit '{instanceId}' maxHp must be > 0, got {maxHp}.");
            }

            if (currentHp < 0 || currentHp > maxHp)
            {
                throw new SaveCorruptedException(
                    $"Unit '{instanceId}' currentHp ({currentHp}) violates 0 <= CurrentHp <= MaxHp ({maxHp}).");
            }

            if (atk <= 0)
            {
                throw new SaveCorruptedException($"Unit '{instanceId}' atk must be > 0, got {atk}.");
            }

            if (def < 0)
            {
                throw new SaveCorruptedException($"Unit '{instanceId}' def cannot be negative, got {def}.");
            }

            if (movePoints < 0)
            {
                throw new SaveCorruptedException(
                    $"Unit '{instanceId}' movePoints cannot be negative, got {movePoints}.");
            }

            if (skillStates == null)
            {
                throw new SaveCorruptedException($"Unit '{instanceId}' skillStates cannot be null.");
            }

            if (activeBuffs == null)
            {
                throw new SaveCorruptedException($"Unit '{instanceId}' activeBuffs cannot be null.");
            }

            if (remainingMovePoints < 0 || remainingMovePoints > movePoints)
            {
                throw new SaveCorruptedException(
                    $"Unit '{instanceId}' remainingMovePoints ({remainingMovePoints}) must be in [0, {movePoints}].");
            }

            _instanceId = instanceId.Trim();
            _faction = faction;
            _unitClass = unitClass;
            _aiType = aiType;
            _position = position;
            _maxHp = maxHp;
            _currentHp = currentHp;
            _atk = atk;
            _def = def;
            _movePoints = movePoints;
            _remainingMovePoints = remainingMovePoints;
            _hasMoved = hasMoved;
            _hasActed = hasActed;
            _isEnragedPhase = isEnragedPhase;
            _skillStates = new List<SkillStateSnapshot>(skillStates);
            _activeBuffs = new List<BuffStateSnapshot>(activeBuffs);
        }

        public string InstanceId => _instanceId;
        public Faction Faction => _faction;
        public UnitClass UnitClass => _unitClass;
        public AIType? AIType => _aiType;
        public HexCoord Position => _position;
        public int MaxHp => _maxHp;
        public int CurrentHp => _currentHp;
        public int Atk => _atk;
        public int Def => _def;
        public int MovePoints => _movePoints;
        public int RemainingMovePoints => _remainingMovePoints;
        public bool HasMoved => _hasMoved;
        public bool HasActed => _hasActed;
        public bool IsEnragedPhase => _isEnragedPhase;
        public IReadOnlyList<SkillStateSnapshot> SkillStates => _skillStates;
        public IReadOnlyList<BuffStateSnapshot> ActiveBuffs => _activeBuffs;
    }

    public sealed class DefenseStructureSnapshot
    {
        private readonly string _id;
        private readonly string _displayName;
        private readonly HexCoord _position;
        private readonly int _maxHp;
        private readonly int _currentHp;
        private readonly int _def;

        public DefenseStructureSnapshot(
            string id,
            string displayName,
            HexCoord position,
            int maxHp,
            int currentHp,
            int def)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new SaveCorruptedException("DefenseStructureSnapshot id cannot be null or empty.");
            }

            if (string.IsNullOrWhiteSpace(displayName))
            {
                throw new SaveCorruptedException("DefenseStructureSnapshot displayName cannot be null or empty.");
            }

            if (maxHp <= 0)
            {
                throw new SaveCorruptedException($"DefenseStructureSnapshot '{id}' maxHp must be > 0, got {maxHp}.");
            }

            if (currentHp < 0 || currentHp > maxHp)
            {
                throw new SaveCorruptedException(
                    $"DefenseStructureSnapshot '{id}' currentHp ({currentHp}) outside [0, {maxHp}].");
            }

            if (def < 0)
            {
                throw new SaveCorruptedException($"DefenseStructureSnapshot '{id}' def cannot be negative, got {def}.");
            }

            _id = id.Trim();
            _displayName = displayName.Trim();
            _position = position;
            _maxHp = maxHp;
            _currentHp = currentHp;
            _def = def;
        }

        public string Id => _id;
        public string DisplayName => _displayName;
        public HexCoord Position => _position;
        public int MaxHp => _maxHp;
        public int CurrentHp => _currentHp;
        public int Def => _def;
    }

    public sealed class BattleSnapshot
    {
        private readonly string _schemaVersion;
        private readonly DateTime _savedAtUtc;
        private readonly string _levelId;
        private readonly int _unlockedLevelIndex;
        private readonly int _campaignTotalScore;
        private readonly int _currentRound;
        private readonly TurnPhase _currentPhase;
        private readonly BattleMetricsSnapshot _battleMetrics;
        private readonly List<UnitSnapshot> _units;
        private readonly List<SkillStateSnapshot> _playerTacticalSkillStates;
        private readonly List<SquadSlotSelection> _initialSquadDeployment;
        private readonly string _playerName;
        private readonly DifficultyLevel _difficulty;
        private readonly DefenseStructureSnapshot _defenseStructure;

        public BattleSnapshot(
            string schemaVersion,
            DateTime savedAtUtc,
            string levelId,
            int unlockedLevelIndex,
            int campaignTotalScore,
            int currentRound,
            TurnPhase currentPhase,
            BattleMetricsSnapshot battleMetrics,
            IReadOnlyList<UnitSnapshot> units,
            IReadOnlyList<SkillStateSnapshot> playerTacticalSkillStates = null,
            IReadOnlyList<SquadSlotSelection> initialSquadDeployment = null,
            string playerName = CampaignProfile.DefaultPlayerName,
            DifficultyLevel difficulty = DifficultyLevel.Normal,
            DefenseStructureSnapshot defenseStructure = null)
        {
            if (string.IsNullOrWhiteSpace(schemaVersion))
            {
                throw new SaveCorruptedException("BattleSnapshot schemaVersion cannot be empty.");
            }

            if (string.IsNullOrWhiteSpace(levelId))
            {
                throw new SaveCorruptedException("BattleSnapshot levelId cannot be empty.");
            }

            if (unlockedLevelIndex < 1)
            {
                throw new SaveCorruptedException(
                    $"BattleSnapshot unlockedLevelIndex must be >= 1, got {unlockedLevelIndex}.");
            }

            if (campaignTotalScore < 0)
            {
                throw new SaveCorruptedException(
                    $"BattleSnapshot campaignTotalScore cannot be negative: {campaignTotalScore}.");
            }

            if (currentRound < 1)
            {
                throw new SaveCorruptedException($"BattleSnapshot currentRound must be >= 1, got {currentRound}.");
            }

            if (currentPhase != TurnPhase.PlayerPhase)
            {
                throw new SaveCorruptedException(
                    $"BattleSnapshot can only represent a consistent PlayerPhase state, got {currentPhase}.");
            }

            if (units == null || units.Count == 0)
            {
                throw new SaveCorruptedException("BattleSnapshot must contain at least one unit.");
            }

            var seenIds = new HashSet<string>(StringComparer.Ordinal);
            var occupiedCoords = new HashSet<HexCoord>();
            _units = new List<UnitSnapshot>(units.Count);
            for (int i = 0; i < units.Count; i++)
            {
                UnitSnapshot unit = units[i];
                if (unit == null)
                {
                    throw new SaveCorruptedException("BattleSnapshot contains a null unit entry.");
                }

                if (!seenIds.Add(unit.InstanceId))
                {
                    throw new SaveCorruptedException(
                        $"BattleSnapshot contains duplicate unit instanceId '{unit.InstanceId}'.");
                }

                if (unit.CurrentHp > 0 && !occupiedCoords.Add(unit.Position))
                {
                    throw new SaveCorruptedException(
                        $"BattleSnapshot has overlapping alive units at coordinate {unit.Position}.");
                }

                _units.Add(unit);
            }

            _playerTacticalSkillStates = playerTacticalSkillStates != null
                ? new List<SkillStateSnapshot>(playerTacticalSkillStates)
                : new List<SkillStateSnapshot>();

            _initialSquadDeployment = initialSquadDeployment != null
                ? new List<SquadSlotSelection>(initialSquadDeployment)
                : new List<SquadSlotSelection>();

            _schemaVersion = schemaVersion;
            _savedAtUtc = savedAtUtc.Kind == DateTimeKind.Utc
                ? savedAtUtc
                : savedAtUtc.ToUniversalTime();
            _levelId = levelId.Trim();
            _unlockedLevelIndex = unlockedLevelIndex;
            _campaignTotalScore = campaignTotalScore;
            _currentRound = currentRound;
            _currentPhase = currentPhase;
            _battleMetrics = battleMetrics;
            _playerName = CampaignProfile.TryValidatePlayerName(playerName, out string normalizedName, out _)
                ? normalizedName
                : CampaignProfile.DefaultPlayerName;
            if (!Enum.IsDefined(typeof(DifficultyLevel), difficulty))
            {
                throw new SaveCorruptedException($"BattleSnapshot invalid difficulty: {difficulty}.");
            }

            _difficulty = difficulty;
            _defenseStructure = defenseStructure;
        }

        public string SchemaVersion => _schemaVersion;
        public DateTime SavedAtUtc => _savedAtUtc;
        public string LevelId => _levelId;
        public int UnlockedLevelIndex => _unlockedLevelIndex;
        public int CampaignTotalScore => _campaignTotalScore;
        public int CurrentRound => _currentRound;
        public TurnPhase CurrentPhase => _currentPhase;
        public BattleMetricsSnapshot BattleMetrics => _battleMetrics;
        public IReadOnlyList<UnitSnapshot> Units => _units;
        public IReadOnlyList<SkillStateSnapshot> PlayerTacticalSkillStates => _playerTacticalSkillStates;
        public IReadOnlyList<SquadSlotSelection> InitialSquadDeployment => _initialSquadDeployment;
        public string PlayerName => _playerName;
        public DifficultyLevel Difficulty => _difficulty;
        public DefenseStructureSnapshot DefenseStructure => _defenseStructure;
    }
}
