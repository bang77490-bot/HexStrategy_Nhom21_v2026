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

        public CombatBalance(
            float triangleAdvantageMultiplier,
            float triangleDisadvantageMultiplier,
            float flankingMultiplier,
            float counterAttackMultiplier,
            int minFinalDamage)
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

            _triangleAdvantageMultiplier = triangleAdvantageMultiplier;
            _triangleDisadvantageMultiplier = triangleDisadvantageMultiplier;
            _flankingMultiplier = flankingMultiplier;
            _counterAttackMultiplier = counterAttackMultiplier;
            _minFinalDamage = minFinalDamage;
        }

        public float TriangleAdvantageMultiplier => _triangleAdvantageMultiplier;
        public float TriangleDisadvantageMultiplier => _triangleDisadvantageMultiplier;
        public float FlankingMultiplier => _flankingMultiplier;
        public float CounterAttackMultiplier => _counterAttackMultiplier;
        public int MinFinalDamage => _minFinalDamage;
    }

    public sealed class ScoringBalance
    {
        private readonly int _killBonus;
        private readonly int _survivingUnitBonus;
        private readonly int _parTurnSavedBonus;
        private readonly int _flankHitBonus;
        private readonly int _collisionHitBonus;

        public ScoringBalance(
            int killBonus,
            int survivingUnitBonus,
            int parTurnSavedBonus,
            int flankHitBonus,
            int collisionHitBonus)
        {
            if (killBonus < 0 || survivingUnitBonus < 0 || parTurnSavedBonus < 0 ||
                flankHitBonus < 0 || collisionHitBonus < 0)
            {
                throw new InvalidLevelDataException("Scoring bonus values cannot be negative.");
            }

            _killBonus = killBonus;
            _survivingUnitBonus = survivingUnitBonus;
            _parTurnSavedBonus = parTurnSavedBonus;
            _flankHitBonus = flankHitBonus;
            _collisionHitBonus = collisionHitBonus;
        }

        public int KillBonus => _killBonus;
        public int SurvivingUnitBonus => _survivingUnitBonus;
        public int ParTurnSavedBonus => _parTurnSavedBonus;
        public int FlankHitBonus => _flankHitBonus;
        public int CollisionHitBonus => _collisionHitBonus;
    }

    public sealed class TerrainConfig
    {
        private readonly TerrainType _terrainType;
        private readonly int _moveCost;
        private readonly int _defenseBonus;
        private readonly float _attackMultiplier;
        private readonly int _archerRangeBonus;
        private readonly bool _isPassable;
        private readonly bool _triggersCollision;

        public TerrainConfig(
            TerrainType terrainType,
            int moveCost,
            int defenseBonus,
            float attackMultiplier,
            int archerRangeBonus,
            bool isPassable,
            bool triggersCollision)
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
            _triggersCollision = triggersCollision;
        }

        public TerrainType TerrainType => _terrainType;
        public int MoveCost => _moveCost;
        public int DefenseBonus => _defenseBonus;
        public float AttackMultiplier => _attackMultiplier;
        public int ArcherRangeBonus => _archerRangeBonus;
        public bool IsPassable => _isPassable;
        public bool TriggersCollision => _triggersCollision;
    }

    public sealed class SkillConfig
    {
        private readonly string _skillId;
        private readonly SkillType _skillType;
        private readonly int _minRange;
        private readonly int _maxRange;
        private readonly int _cooldown;
        private readonly float _damageMultiplier;
        private readonly int _pushDistance;
        private readonly int _collisionDamage;
        private readonly bool _triggersCounter;
        private readonly float _damageReduction;
        private readonly int _durationRounds;
        private readonly int _healAmount;

        public SkillConfig(
            string skillId,
            SkillType skillType,
            int minRange,
            int maxRange,
            int cooldown,
            float damageMultiplier = 0f,
            int pushDistance = 0,
            int collisionDamage = 0,
            bool triggersCounter = false,
            float damageReduction = 0f,
            int durationRounds = 0,
            int healAmount = 0)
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

            if (cooldown < 0)
            {
                throw new InvalidLevelDataException($"Skill {skillId} cooldown cannot be negative: {cooldown}.");
            }

            switch (skillType)
            {
                case SkillType.Push:
                    if (damageMultiplier <= 0f || pushDistance < 1 || collisionDamage < 0)
                    {
                        throw new InvalidLevelDataException(
                            $"Push skill {skillId} has invalid parameters (damageMultiplier={damageMultiplier}, pushDistance={pushDistance}, collisionDamage={collisionDamage}).");
                    }

                    break;
                case SkillType.Guard:
                    if (damageReduction <= 0f || damageReduction >= 1f || durationRounds < 1)
                    {
                        throw new InvalidLevelDataException(
                            $"Guard skill {skillId} has invalid parameters (damageReduction={damageReduction}, durationRounds={durationRounds}).");
                    }

                    break;
                case SkillType.Heal:
                    if (healAmount <= 0)
                    {
                        throw new InvalidLevelDataException(
                            $"Heal skill {skillId} must have healAmount > 0, got {healAmount}.");
                    }

                    break;
                default:
                    throw new InvalidLevelDataException($"Unsupported SkillType {skillType} for skill {skillId}.");
            }

            _skillId = skillId;
            _skillType = skillType;
            _minRange = minRange;
            _maxRange = maxRange;
            _cooldown = cooldown;
            _damageMultiplier = damageMultiplier;
            _pushDistance = pushDistance;
            _collisionDamage = collisionDamage;
            _triggersCounter = triggersCounter;
            _damageReduction = damageReduction;
            _durationRounds = durationRounds;
            _healAmount = healAmount;
        }

        public string SkillId => _skillId;
        public SkillType SkillType => _skillType;
        public int MinRange => _minRange;
        public int MaxRange => _maxRange;
        public int Cooldown => _cooldown;
        public float DamageMultiplier => _damageMultiplier;
        public int PushDistance => _pushDistance;
        public int CollisionDamage => _collisionDamage;
        public bool TriggersCounter => _triggersCounter;
        public float DamageReduction => _damageReduction;
        public int DurationRounds => _durationRounds;
        public int HealAmount => _healAmount;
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

    public sealed class BalanceConfig
    {
        private readonly string _schemaVersion;
        private readonly CombatBalance _combat;
        private readonly ScoringBalance _scoring;
        private readonly Dictionary<TerrainType, TerrainConfig> _terrains;
        private readonly Dictionary<string, SkillConfig> _skills;
        private readonly Dictionary<UnitClass, UnitClassConfig> _units;

        public BalanceConfig(
            string schemaVersion,
            CombatBalance combat,
            ScoringBalance scoring,
            IReadOnlyDictionary<TerrainType, TerrainConfig> terrains,
            IReadOnlyDictionary<string, SkillConfig> skills,
            IReadOnlyDictionary<UnitClass, UnitClassConfig> units)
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
        }

        public string SchemaVersion => _schemaVersion;
        public CombatBalance Combat => _combat;
        public ScoringBalance Scoring => _scoring;
        public IReadOnlyDictionary<TerrainType, TerrainConfig> Terrains => _terrains;
        public IReadOnlyDictionary<string, SkillConfig> Skills => _skills;
        public IReadOnlyDictionary<UnitClass, UnitClassConfig> Units => _units;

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
