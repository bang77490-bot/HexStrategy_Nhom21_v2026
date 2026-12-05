using System;
using System.Collections.Generic;
using HexStrategy.Core.Exceptions;

namespace HexStrategy.Core.Entities
{
    public sealed class CombatBalance
    {
        private readonly float _triangleAdvantageMultiplier;
        private readonly float _triangleDisadvantageMultiplier;
        private readonly float _flankingMultiplier;
        private readonly float _counterAttackMultiplier;
        private readonly int _minFinalDamage;
        private readonly float _remainingMpAttackBonusPerPoint;

        public CombatBalance(
            float triangleAdvantageMultiplier,
            float triangleDisadvantageMultiplier,
            float flankingMultiplier,
            float counterAttackMultiplier,
            int minFinalDamage,
            float remainingMpAttackBonusPerPoint = 0.08f)
        {
            if (triangleAdvantageMultiplier <= 1.0f)
            {
                throw new InvalidLevelDataException(
                    $"triangleAdvantageMultiplier must be > 1.0, got {triangleAdvantageMultiplier}.");
            }

            if (triangleDisadvantageMultiplier <= 0.0f || triangleDisadvantageMultiplier >= 1.0f)
            {
                throw new InvalidLevelDataException(
                    $"triangleDisadvantageMultiplier must be in (0, 1), got {triangleDisadvantageMultiplier}.");
            }

            if (flankingMultiplier <= 0.0f)
            {
                throw new InvalidLevelDataException($"flankingMultiplier must be > 0, got {flankingMultiplier}.");
            }

            if (counterAttackMultiplier <= 0.0f)
            {
                throw new InvalidLevelDataException(
                    $"counterAttackMultiplier must be > 0, got {counterAttackMultiplier}.");
            }

            if (minFinalDamage < 1)
            {
                throw new InvalidLevelDataException($"minFinalDamage must be >= 1, got {minFinalDamage}.");
            }

            if (remainingMpAttackBonusPerPoint < 0.0f)
            {
                throw new InvalidLevelDataException(
                    $"remainingMpAttackBonusPerPoint cannot be negative, got {remainingMpAttackBonusPerPoint}.");
            }

            _triangleAdvantageMultiplier = triangleAdvantageMultiplier;
            _triangleDisadvantageMultiplier = triangleDisadvantageMultiplier;
            _flankingMultiplier = flankingMultiplier;
            _counterAttackMultiplier = counterAttackMultiplier;
            _minFinalDamage = minFinalDamage;
            _remainingMpAttackBonusPerPoint = remainingMpAttackBonusPerPoint;
        }

        public float TriangleAdvantageMultiplier => _triangleAdvantageMultiplier;
        public float TriangleDisadvantageMultiplier => _triangleDisadvantageMultiplier;
        public float FlankingMultiplier => _flankingMultiplier;
        public float CounterAttackMultiplier => _counterAttackMultiplier;
        public int MinFinalDamage => _minFinalDamage;
        public float RemainingMpAttackBonusPerPoint => _remainingMpAttackBonusPerPoint;
    }

    public sealed class ScoringBalance
    {
        private readonly int _killBonus;
        private readonly int _survivingUnitBonus;
        private readonly int _parTurnSavedBonus;
        private readonly int _flankHitBonus;

        public ScoringBalance(
            int killBonus,
            int survivingUnitBonus,
            int parTurnSavedBonus,
            int flankHitBonus)
        {
            if (killBonus < 0 || survivingUnitBonus < 0 || parTurnSavedBonus < 0 || flankHitBonus < 0)
            {
                throw new InvalidLevelDataException("Scoring bonus values cannot be negative.");
            }

            _killBonus = killBonus;
            _survivingUnitBonus = survivingUnitBonus;
            _parTurnSavedBonus = parTurnSavedBonus;
            _flankHitBonus = flankHitBonus;
        }

        public int KillBonus => _killBonus;
        public int SurvivingUnitBonus => _survivingUnitBonus;
        public int ParTurnSavedBonus => _parTurnSavedBonus;
        public int FlankHitBonus => _flankHitBonus;
    }

    public sealed class TerrainConfig
    {
        private readonly TerrainType _terrainType;
        private readonly int _moveCost;
        private readonly int _defenseBonus;
        private readonly float _attackMultiplier;
        private readonly int _archerRangeBonus;
        private readonly bool _isPassable;

        public TerrainConfig(
            TerrainType terrainType,
            int moveCost,
            int defenseBonus,
            float attackMultiplier,
            int archerRangeBonus,
            bool isPassable)
        {
            if (moveCost < 1)
            {
                throw new InvalidLevelDataException($"Terrain {terrainType} moveCost must be >= 1, got {moveCost}.");
            }

            if (defenseBonus < 0)
            {
                throw new InvalidLevelDataException(
                    $"Terrain {terrainType} defenseBonus cannot be negative, got {defenseBonus}.");
            }

            if (attackMultiplier <= 0f)
            {
                throw new InvalidLevelDataException(
                    $"Terrain {terrainType} attackMultiplier must be > 0, got {attackMultiplier}.");
            }

            if (archerRangeBonus < 0)
            {
                throw new InvalidLevelDataException(
                    $"Terrain {terrainType} archerRangeBonus cannot be negative, got {archerRangeBonus}.");
            }

            if (terrainType == TerrainType.Obstacle && isPassable)
            {
                throw new InvalidLevelDataException("Terrain Obstacle must have isPassable == false.");
            }

            _terrainType = terrainType;
            _moveCost = moveCost;
            _defenseBonus = defenseBonus;
            _attackMultiplier = attackMultiplier;
            _archerRangeBonus = archerRangeBonus;
            _isPassable = isPassable;
        }

        public TerrainType TerrainType => _terrainType;
        public int MoveCost => _moveCost;
        public int DefenseBonus => _defenseBonus;
        public float AttackMultiplier => _attackMultiplier;
        public int ArcherRangeBonus => _archerRangeBonus;
        public bool IsPassable => _isPassable;
    }

    public sealed class SkillConfig
    {
        private readonly string _skillId;
        private readonly SkillType _skillType;
        private readonly int _minRange;
        private readonly int _maxRange;
        private readonly int _cooldownTurns;
        private readonly int _maxUsesPerBattle;
        private readonly float _damageMultiplier;
        private readonly int _baseDamage;
        private readonly int _lineLength;
        private readonly int _retreatDistance;
        private readonly int _aoeRadius;
        private readonly bool _triggersCounter;
        private readonly int _defenseBonus;
        private readonly float _damageReduction;
        private readonly float _attackBonusMultiplier;
        private readonly int _durationRounds;
        private readonly int _healAmount;
        private readonly int _blockHits;
        private readonly int _healPerTargetHit;
        private readonly int _movePointsPenalty;

        public SkillConfig(
            string skillId,
            SkillType skillType,
            int minRange,
            int maxRange,
            int cooldownTurns,
            int maxUsesPerBattle = 0,
            float damageMultiplier = 0f,
            int baseDamage = 0,
            int lineLength = 0,
            int retreatDistance = 0,
            int aoeRadius = 0,
            bool triggersCounter = false,
            int defenseBonus = 0,
            float damageReduction = 0f,
            float attackBonusMultiplier = 0f,
            int durationRounds = 0,
            int healAmount = 0,
            int blockHits = 0,
            int healPerTargetHit = 0,
            int movePointsPenalty = 0)
        {
            if (string.IsNullOrWhiteSpace(skillId))
            {
                throw new InvalidLevelDataException("SkillConfig skillId cannot be null or empty.");
            }

            if (minRange < 0 || maxRange < minRange)
            {
                throw new InvalidLevelDataException(
                    $"Skill {skillId} range invariant violated: min={minRange}, max={maxRange}.");
            }

            if (cooldownTurns < 0)
            {
                throw new InvalidLevelDataException(
                    $"Skill {skillId} cooldownTurns cannot be negative: {cooldownTurns}.");
            }

            if (maxUsesPerBattle < 0)
            {
                throw new InvalidLevelDataException(
                    $"Skill {skillId} maxUsesPerBattle cannot be negative: {maxUsesPerBattle}.");
            }

            switch (skillType)
            {
                case SkillType.Heal:
                    if (healAmount <= 0)
                    {
                        throw new InvalidLevelDataException(
                            $"Heal skill {skillId} must have healAmount > 0, got {healAmount}.");
                    }

                    break;

                case SkillType.Whirlwind:
                    if (damageMultiplier <= 0f || healPerTargetHit < 0)
                    {
                        throw new InvalidLevelDataException(
                            $"Whirlwind skill {skillId} has invalid parameters (damageMultiplier={damageMultiplier}, healPerTargetHit={healPerTargetHit}).");
                    }

                    break;

                case SkillType.PiercingThrust:
                    if (damageMultiplier <= 0f || lineLength < 2 || movePointsPenalty < 0 || durationRounds < 0)
                    {
                        throw new InvalidLevelDataException(
                            $"PiercingThrust skill {skillId} has invalid parameters (damageMultiplier={damageMultiplier}, lineLength={lineLength}, movePointsPenalty={movePointsPenalty}, durationRounds={durationRounds}).");
                    }

                    break;

                case SkillType.AttackBuff:
                    if (attackBonusMultiplier <= 0f || durationRounds < 1)
                    {
                        throw new InvalidLevelDataException(
                            $"AttackBuff skill {skillId} has invalid parameters (attackBonusMultiplier={attackBonusMultiplier}, durationRounds={durationRounds}).");
                    }

                    break;

                case SkillType.Guard:
                    if (defenseBonus < 0 ||
                        damageReduction <= 0f ||
                        damageReduction > 1f ||
                        aoeRadius < 1 ||
                        blockHits < 0 ||
                        durationRounds < 0 ||
                        (blockHits == 0 && durationRounds < 1))
                    {
                        throw new InvalidLevelDataException(
                            $"Guard skill {skillId} has invalid parameters (damageReduction={damageReduction}, aoeRadius={aoeRadius}, blockHits={blockHits}, durationRounds={durationRounds}).");
                    }

                    break;

                case SkillType.RetreatShot:
                    if (damageMultiplier <= 0f || retreatDistance < 1)
                    {
                        throw new InvalidLevelDataException(
                            $"RetreatShot skill {skillId} has invalid parameters (damageMultiplier={damageMultiplier}, retreatDistance={retreatDistance}).");
                    }

                    break;

                case SkillType.SiegeQuake:
                    if (damageMultiplier <= 0f || defenseBonus < 0 || damageReduction < 0f ||
                        damageReduction >= 1f || durationRounds < 1)
                    {
                        throw new InvalidLevelDataException(
                            $"SiegeQuake skill {skillId} has invalid parameters (damageMultiplier={damageMultiplier}, defenseBonus={defenseBonus}, damageReduction={damageReduction}, durationRounds={durationRounds}).");
                    }

                    break;

                case SkillType.StoneBarrage:
                case SkillType.FireArrowVolley:
                    if (baseDamage <= 0 || aoeRadius < 1)
                    {
                        throw new InvalidLevelDataException(
                            $"{skillType} skill {skillId} has invalid parameters (baseDamage={baseDamage}, aoeRadius={aoeRadius}).");
                    }

                    break;

                default:
                    throw new InvalidLevelDataException($"Unsupported SkillType {skillType} for skill {skillId}.");
            }

            _skillId = skillId;
            _skillType = skillType;
            _minRange = minRange;
            _maxRange = maxRange;
            _cooldownTurns = cooldownTurns;
            _maxUsesPerBattle = maxUsesPerBattle;
            _damageMultiplier = damageMultiplier;
            _baseDamage = baseDamage;
            _lineLength = lineLength;
            _retreatDistance = retreatDistance;
            _aoeRadius = aoeRadius;
            _triggersCounter = triggersCounter;
            _defenseBonus = defenseBonus;
            _damageReduction = damageReduction;
            _attackBonusMultiplier = attackBonusMultiplier;
            _durationRounds = durationRounds;
            _healAmount = healAmount;
            _blockHits = blockHits;
            _healPerTargetHit = healPerTargetHit;
            _movePointsPenalty = movePointsPenalty;
        }

        public string SkillId => _skillId;
        public SkillType SkillType => _skillType;
        public int MinRange => _minRange;
        public int MaxRange => _maxRange;
        public int CooldownTurns => _cooldownTurns;
        public int Cooldown => _cooldownTurns;
        public int MaxUsesPerBattle => _maxUsesPerBattle;
        public float DamageMultiplier => _damageMultiplier;
        public int BaseDamage => _baseDamage;
        public int LineLength => _lineLength;
        public int RetreatDistance => _retreatDistance;
        public int AoeRadius => _aoeRadius;
        public bool TriggersCounter => _triggersCounter;
        public int DefenseBonus => _defenseBonus;
        public float DamageReduction => _damageReduction;
        public float AttackBonusMultiplier => _attackBonusMultiplier;
        public int DurationRounds => _durationRounds;
        public int HealAmount => _healAmount;
        public int BlockHits => _blockHits;
        public int HealPerTargetHit => _healPerTargetHit;
        public int MovePointsPenalty => _movePointsPenalty;
    }

    public sealed class UnitClassConfig
    {
        private readonly UnitClass _unitClass;
        private readonly WeaponType _weaponType;
        private readonly int _maxHp;
        private readonly int _atk;
        private readonly int _def;
        private readonly int _movePoints;
        private readonly int _minRange;
        private readonly int _maxRange;
        private readonly bool _canMeleeCounter;
        private readonly IReadOnlyList<string> _skills;
        private readonly float _enrageHpThreshold;

        public UnitClassConfig(
            UnitClass unitClass,
            WeaponType weaponType,
            int maxHp,
            int atk,
            int def,
            int movePoints,
            int minRange,
            int maxRange,
            bool canMeleeCounter,
            IReadOnlyList<string> skills,
            float enrageHpThreshold = 0.50f)
        {
            if (maxHp <= 0)
            {
                throw new InvalidLevelDataException($"UnitClass {unitClass} maxHp must be > 0, got {maxHp}.");
            }

            if (atk <= 0)
            {
                throw new InvalidLevelDataException($"UnitClass {unitClass} atk must be > 0, got {atk}.");
            }

            if (def < 0)
            {
                throw new InvalidLevelDataException($"UnitClass {unitClass} def cannot be negative, got {def}.");
            }

            if (movePoints < 0)
            {
                throw new InvalidLevelDataException(
                    $"UnitClass {unitClass} movePoints cannot be negative, got {movePoints}.");
            }

            if (minRange < 1 || maxRange < minRange)
            {
                throw new InvalidLevelDataException(
                    $"UnitClass {unitClass} range invariant violated: min={minRange}, max={maxRange}.");
            }

            if (skills == null)
            {
                throw new InvalidLevelDataException($"UnitClass {unitClass} skills list cannot be null.");
            }

            if (unitClass == UnitClass.Boss && (enrageHpThreshold <= 0f || enrageHpThreshold >= 1f))
            {
                throw new InvalidLevelDataException(
                    $"Boss enrageHpThreshold must be in (0, 1), got {enrageHpThreshold}.");
            }

            var skillCopy = new List<string>(skills.Count);
            for (int i = 0; i < skills.Count; i++)
            {
                if (string.IsNullOrWhiteSpace(skills[i]))
                {
                    throw new InvalidLevelDataException($"UnitClass {unitClass} contains empty skill id.");
                }

                skillCopy.Add(skills[i]);
            }

            _unitClass = unitClass;
            _weaponType = weaponType;
            _maxHp = maxHp;
            _atk = atk;
            _def = def;
            _movePoints = movePoints;
            _minRange = minRange;
            _maxRange = maxRange;
            _canMeleeCounter = canMeleeCounter;
            _skills = skillCopy;
            _enrageHpThreshold = enrageHpThreshold;
        }

        public UnitClass UnitClass => _unitClass;
        public WeaponType WeaponType => _weaponType;
        public int MaxHp => _maxHp;
        public int Atk => _atk;
        public int Def => _def;
        public int MovePoints => _movePoints;
        public int MinRange => _minRange;
        public int MaxRange => _maxRange;
        public bool CanMeleeCounter => _canMeleeCounter;
        public IReadOnlyList<string> Skills => _skills;
        public float EnrageHpThreshold => _enrageHpThreshold;
    }

    public sealed class DifficultyConfig
    {
        private readonly DifficultyLevel _difficulty;
        private readonly string _displayName;
        private readonly float _enemyStatMultiplier;
        private readonly float _aiTacticalFocusMultiplier;
        private readonly float _aiSkillUsageBonus;
        private readonly float _scoreMultiplier;

        public DifficultyConfig(
            DifficultyLevel difficulty,
            string displayName,
            float enemyStatMultiplier,
            float aiTacticalFocusMultiplier,
            float aiSkillUsageBonus,
            float scoreMultiplier = 1.0f)
        {
            if (!Enum.IsDefined(typeof(DifficultyLevel), difficulty))
            {
                throw new InvalidLevelDataException($"Unsupported DifficultyLevel: {difficulty}.");
            }

            if (string.IsNullOrWhiteSpace(displayName))
            {
                throw new InvalidLevelDataException($"Difficulty '{difficulty}' displayName cannot be empty.");
            }

            if (enemyStatMultiplier <= 0f || enemyStatMultiplier > 3f)
            {
                throw new InvalidLevelDataException(
                    $"Difficulty '{difficulty}' enemyStatMultiplier must be in (0, 3], got {enemyStatMultiplier}.");
            }

            if (aiTacticalFocusMultiplier < 0f || aiTacticalFocusMultiplier > 3f)
            {
                throw new InvalidLevelDataException(
                    $"Difficulty '{difficulty}' aiTacticalFocusMultiplier must be in [0, 3], got {aiTacticalFocusMultiplier}.");
            }

            if (scoreMultiplier <= 0f || scoreMultiplier > 5f || float.IsNaN(scoreMultiplier) || float.IsInfinity(scoreMultiplier))
            {
                throw new InvalidLevelDataException(
                    $"Difficulty '{difficulty}' scoreMultiplier must be in (0, 5], got {scoreMultiplier}.");
            }

            _difficulty = difficulty;
            _displayName = displayName.Trim();
            _enemyStatMultiplier = enemyStatMultiplier;
            _aiTacticalFocusMultiplier = aiTacticalFocusMultiplier;
            _aiSkillUsageBonus = aiSkillUsageBonus;
            _scoreMultiplier = scoreMultiplier;
        }

        public DifficultyLevel Difficulty => _difficulty;
        public string DisplayName => _displayName;
        public float EnemyStatMultiplier => _enemyStatMultiplier;
        public float AiTacticalFocusMultiplier => _aiTacticalFocusMultiplier;
        public float AiSkillUsageBonus => _aiSkillUsageBonus;
        public float ScoreMultiplier => _scoreMultiplier;
    }

    public sealed class DefenseObjectiveDefaultsConfig
    {
        private readonly string _defaultName;
        private readonly int _defaultMaxHp;
        private readonly int _defaultDef;

        public DefenseObjectiveDefaultsConfig(string defaultName, int defaultMaxHp, int defaultDef)
        {
            if (string.IsNullOrWhiteSpace(defaultName))
            {
                throw new InvalidLevelDataException("DefenseObjectiveDefaultsConfig defaultName cannot be empty.");
            }

            if (defaultMaxHp <= 0)
            {
                throw new InvalidLevelDataException(
                    $"DefenseObjectiveDefaultsConfig defaultMaxHp must be > 0, got {defaultMaxHp}.");
            }

            if (defaultDef < 0)
            {
                throw new InvalidLevelDataException(
                    $"DefenseObjectiveDefaultsConfig defaultDef cannot be negative, got {defaultDef}.");
            }

            _defaultName = defaultName.Trim();
            _defaultMaxHp = defaultMaxHp;
            _defaultDef = defaultDef;
        }

        public string DefaultName => _defaultName;
        public int DefaultMaxHp => _defaultMaxHp;
        public int DefaultDef => _defaultDef;
    }

    public sealed class BalanceConfig
    {
        private readonly string _schemaVersion;
        private readonly CombatBalance _combat;
        private readonly ScoringBalance _scoring;
        private readonly Dictionary<TerrainType, TerrainConfig> _terrains;
        private readonly Dictionary<string, SkillConfig> _skills;
        private readonly Dictionary<UnitClass, UnitClassConfig> _units;
        private readonly List<string> _playerTacticalSkills;
        private readonly Dictionary<DifficultyLevel, DifficultyConfig> _difficulties;
        private readonly DefenseObjectiveDefaultsConfig _defenseObjective;

        public BalanceConfig(
            string schemaVersion,
            CombatBalance combat,
            ScoringBalance scoring,
            IReadOnlyDictionary<TerrainType, TerrainConfig> terrains,
            IReadOnlyDictionary<string, SkillConfig> skills,
            IReadOnlyDictionary<UnitClass, UnitClassConfig> units,
            IReadOnlyList<string> playerTacticalSkills = null,
            IReadOnlyDictionary<DifficultyLevel, DifficultyConfig> difficulties = null,
            DefenseObjectiveDefaultsConfig defenseObjective = null)
        {
            if (string.IsNullOrWhiteSpace(schemaVersion))
            {
                throw new InvalidLevelDataException("BalanceConfig schemaVersion cannot be empty.");
            }

            _schemaVersion = schemaVersion;
            _combat = combat ?? throw new InvalidLevelDataException("BalanceConfig combat section is required.");
            _scoring = scoring ?? throw new InvalidLevelDataException("BalanceConfig scoring section is required.");

            if (terrains == null)
            {
                throw new InvalidLevelDataException("BalanceConfig terrains section is required.");
            }

            if (skills == null)
            {
                throw new InvalidLevelDataException("BalanceConfig skills section is required.");
            }

            if (units == null)
            {
                throw new InvalidLevelDataException("BalanceConfig units section is required.");
            }

            _terrains = new Dictionary<TerrainType, TerrainConfig>();
            foreach (TerrainType terrainType in Enum.GetValues(typeof(TerrainType)))
            {
                if (!terrains.TryGetValue(terrainType, out TerrainConfig terrainCfg) || terrainCfg == null)
                {
                    throw new InvalidLevelDataException($"BalanceConfig is missing terrain definition: {terrainType}.");
                }

                _terrains[terrainType] = terrainCfg;
            }

            _skills = new Dictionary<string, SkillConfig>(StringComparer.Ordinal);
            foreach (KeyValuePair<string, SkillConfig> pair in skills)
            {
                if (string.IsNullOrWhiteSpace(pair.Key) || pair.Value == null)
                {
                    throw new InvalidLevelDataException("BalanceConfig contains null or empty skill entry.");
                }

                _skills[pair.Key] = pair.Value;
            }

            _units = new Dictionary<UnitClass, UnitClassConfig>();
            foreach (UnitClass unitClass in Enum.GetValues(typeof(UnitClass)))
            {
                if (!units.TryGetValue(unitClass, out UnitClassConfig unitCfg) || unitCfg == null)
                {
                    throw new InvalidLevelDataException($"BalanceConfig is missing unit class definition: {unitClass}.");
                }

                for (int i = 0; i < unitCfg.Skills.Count; i++)
                {
                    string skillId = unitCfg.Skills[i];
                    if (!_skills.ContainsKey(skillId))
                    {
                        throw new InvalidLevelDataException(
                            $"UnitClass {unitClass} references unknown skill '{skillId}'.");
                    }
                }

                _units[unitClass] = unitCfg;
            }

            _playerTacticalSkills = new List<string>();
            if (playerTacticalSkills != null)
            {
                var seenTactical = new HashSet<string>(StringComparer.Ordinal);
                for (int i = 0; i < playerTacticalSkills.Count; i++)
                {
                    string tacticalId = playerTacticalSkills[i];
                    if (string.IsNullOrWhiteSpace(tacticalId) || !_skills.ContainsKey(tacticalId))
                    {
                        throw new InvalidLevelDataException(
                            $"BalanceConfig playerTacticalSkills references unknown skill '{tacticalId}'.");
                    }

                    if (seenTactical.Add(tacticalId))
                    {
                        _playerTacticalSkills.Add(tacticalId);
                    }
                }
            }

            _difficulties = new Dictionary<DifficultyLevel, DifficultyConfig>();
            if (difficulties != null && difficulties.Count > 0)
            {
                foreach (DifficultyLevel level in Enum.GetValues(typeof(DifficultyLevel)))
                {
                    if (!difficulties.TryGetValue(level, out DifficultyConfig diffCfg) || diffCfg == null)
                    {
                        throw new InvalidLevelDataException($"BalanceConfig is missing difficulty definition: {level}.");
                    }

                    _difficulties[level] = diffCfg;
                }
            }
            else
            {
                _difficulties[DifficultyLevel.Easy] = new DifficultyConfig(DifficultyLevel.Easy, "Dễ", 0.85f, 0.45f, -40f, 0.80f);
                _difficulties[DifficultyLevel.Normal] = new DifficultyConfig(DifficultyLevel.Normal, "Trung bình", 1.00f, 1.00f, 0f, 1.00f);
                _difficulties[DifficultyLevel.Hard] = new DifficultyConfig(DifficultyLevel.Hard, "Khó", 1.15f, 1.30f, 25f, 1.50f);
            }

            _defenseObjective = defenseObjective ?? new DefenseObjectiveDefaultsConfig("Thành Trì IronHex", 250, 10);
        }

        public string SchemaVersion => _schemaVersion;
        public CombatBalance Combat => _combat;
        public ScoringBalance Scoring => _scoring;
        public IReadOnlyDictionary<TerrainType, TerrainConfig> Terrains => _terrains;
        public IReadOnlyDictionary<string, SkillConfig> Skills => _skills;
        public IReadOnlyDictionary<UnitClass, UnitClassConfig> Units => _units;
        public IReadOnlyList<string> PlayerTacticalSkills => _playerTacticalSkills;
        public IReadOnlyDictionary<DifficultyLevel, DifficultyConfig> Difficulties => _difficulties;
        public DefenseObjectiveDefaultsConfig DefenseObjective => _defenseObjective;

        public DifficultyConfig GetDifficultyConfig(DifficultyLevel difficulty)
        {
            if (!_difficulties.TryGetValue(difficulty, out DifficultyConfig config))
            {
                throw new InvalidLevelDataException($"DifficultyConfig not found for {difficulty}.");
            }

            return config;
        }

        public TerrainConfig GetTerrainConfig(TerrainType terrainType)
        {
            if (!_terrains.TryGetValue(terrainType, out TerrainConfig config))
            {
                throw new InvalidLevelDataException($"TerrainConfig not found for {terrainType}.");
            }

            return config;
        }

        public SkillConfig GetSkillConfig(string skillId)
        {
            if (string.IsNullOrWhiteSpace(skillId) || !_skills.TryGetValue(skillId, out SkillConfig config))
            {
                throw new InvalidLevelDataException($"SkillConfig not found for '{skillId}'.");
            }

            return config;
        }

        public UnitClassConfig GetUnitClassConfig(UnitClass unitClass)
        {
            if (!_units.TryGetValue(unitClass, out UnitClassConfig config))
            {
                throw new InvalidLevelDataException($"UnitClassConfig not found for {unitClass}.");
            }

            return config;
        }
    }
}
