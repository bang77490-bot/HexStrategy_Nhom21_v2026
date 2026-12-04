using System;
using System.Collections.Generic;
using HexStrategy.Core.Exceptions;

namespace HexStrategy.Core.Entities
{
    public readonly struct SpecialTileDefinition
    {
        private readonly HexCoord _coord;
        private readonly TerrainType _terrain;

        public SpecialTileDefinition(HexCoord coord, TerrainType terrain)
        {
            _coord = coord;
            _terrain = terrain;
        }

        public HexCoord Coord => _coord;
        public TerrainType Terrain => _terrain;
    }

    public sealed class EnemySpawnDefinition
    {
        private readonly string _instanceId;
        private readonly UnitClass _unitClass;
        private readonly AIType _aiType;
        private readonly HexCoord _spawnCoord;
        private readonly float _statMultiplier;

        public EnemySpawnDefinition(
            string instanceId,
            UnitClass unitClass,
            AIType aiType,
            HexCoord spawnCoord,
            float statMultiplier)
        {
            if (string.IsNullOrWhiteSpace(instanceId))
            {
                throw new InvalidLevelDataException("EnemySpawnDefinition instanceId cannot be null or empty.");
            }

            if (statMultiplier <= 0f)
            {
                throw new InvalidLevelDataException(
                    $"Enemy '{instanceId}' statMultiplier must be > 0, got {statMultiplier}.");
            }

            _instanceId = instanceId.Trim();
            _unitClass = unitClass;
            _aiType = aiType;
            _spawnCoord = spawnCoord;
            _statMultiplier = statMultiplier;
        }

        public string InstanceId => _instanceId;
        public UnitClass UnitClass => _unitClass;
        public AIType AIType => _aiType;
        public HexCoord SpawnCoord => _spawnCoord;
        public float StatMultiplier => _statMultiplier;
    }

    public sealed class DefenseObjectiveDefinition
    {
        private readonly string _name;
        private readonly int _maxHp;
        private readonly int _def;

        public DefenseObjectiveDefinition(string name, int maxHp, int def)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new InvalidLevelDataException("DefenseObjectiveDefinition name cannot be empty.");
            }

            if (maxHp <= 0)
            {
                throw new InvalidLevelDataException($"DefenseObjective '{name}' maxHp must be > 0, got {maxHp}.");
            }

            if (def < 0)
            {
                throw new InvalidLevelDataException($"DefenseObjective '{name}' def cannot be negative, got {def}.");
            }

            _name = name.Trim();
            _maxHp = maxHp;
            _def = def;
        }

        public string Name => _name;
        public int MaxHp => _maxHp;
        public int Def => _def;
    }

    public sealed class LevelDefinition
    {
        private readonly string _schemaVersion;
        private readonly string _levelId;
        private readonly int _levelIndex;
        private readonly string _title;
        private readonly int _gridWidth;
        private readonly int _gridHeight;
        private readonly int _maxSquadSlots;
        private readonly ObjectiveType _objectiveType;
        private readonly int _targetTurns;
        private readonly int _parTurns;
        private readonly int _maxTurnLimit;
        private readonly int _baseClearScore;
        private readonly HexCoord? _defensePoint;
        private readonly DefenseObjectiveDefinition _defenseObjective;
        private readonly List<HexCoord> _playerSpawnTiles;
        private readonly List<SpecialTileDefinition> _specialTiles;
        private readonly List<EnemySpawnDefinition> _enemies;

        public LevelDefinition(
            string schemaVersion,
            string levelId,
            int levelIndex,
            string title,
            int gridWidth,
            int gridHeight,
            int maxSquadSlots,
            ObjectiveType objectiveType,
            int targetTurns,
            int parTurns,
            int maxTurnLimit,
            int baseClearScore,
            HexCoord? defensePoint,
            IReadOnlyList<HexCoord> playerSpawnTiles,
            IReadOnlyList<SpecialTileDefinition> specialTiles,
            IReadOnlyList<EnemySpawnDefinition> enemies,
            DefenseObjectiveDefinition defenseObjective = null)
        {
            if (string.IsNullOrWhiteSpace(schemaVersion))
            {
                throw new InvalidLevelDataException("LevelDefinition schemaVersion cannot be empty.");
            }

            if (string.IsNullOrWhiteSpace(levelId))
            {
                throw new InvalidLevelDataException("LevelDefinition levelId cannot be empty.");
            }

            if (levelIndex < 1)
            {
                throw new InvalidLevelDataException($"Level '{levelId}' levelIndex must be >= 1, got {levelIndex}.");
            }

            if (string.IsNullOrWhiteSpace(title))
            {
                throw new InvalidLevelDataException($"Level '{levelId}' title cannot be empty.");
            }

            if (gridWidth < 1 || gridHeight < 1)
            {
                throw new InvalidLevelDataException(
                    $"Level '{levelId}' grid dimensions must be positive ({gridWidth}x{gridHeight}).");
            }

            if (maxSquadSlots < 1)
            {
                throw new InvalidLevelDataException(
                    $"Level '{levelId}' maxSquadSlots must be >= 1, got {maxSquadSlots}.");
            }

            if (targetTurns < 0)
            {
                throw new InvalidLevelDataException(
                    $"Level '{levelId}' targetTurns cannot be negative, got {targetTurns}.");
            }

            if (parTurns < 1)
            {
                throw new InvalidLevelDataException($"Level '{levelId}' parTurns must be >= 1, got {parTurns}.");
            }

            if (maxTurnLimit < 1)
            {
                throw new InvalidLevelDataException(
                    $"Level '{levelId}' maxTurnLimit must be >= 1, got {maxTurnLimit}.");
            }

            if (baseClearScore < 0)
            {
                throw new InvalidLevelDataException(
                    $"Level '{levelId}' baseClearScore cannot be negative, got {baseClearScore}.");
            }

            if (playerSpawnTiles == null || playerSpawnTiles.Count != maxSquadSlots)
            {
                throw new InvalidLevelDataException(
                    $"Level '{levelId}' playerSpawnTiles count must equal maxSquadSlots ({maxSquadSlots}).");
            }

            if (specialTiles == null)
            {
                throw new InvalidLevelDataException($"Level '{levelId}' specialTiles cannot be null.");
            }

            if (enemies == null || enemies.Count == 0)
            {
                throw new InvalidLevelDataException($"Level '{levelId}' must define at least one enemy.");
            }

            var obstacleCoords = new HashSet<HexCoord>();
            var specialCoords = new HashSet<HexCoord>();
            _specialTiles = new List<SpecialTileDefinition>(specialTiles.Count);
            for (int i = 0; i < specialTiles.Count; i++)
            {
                SpecialTileDefinition tile = specialTiles[i];
                if (!tile.Coord.IsInOddRBounds(gridWidth, gridHeight))
                {
                    throw new InvalidLevelDataException(
                        $"Level '{levelId}' specialTile {tile.Coord} is out of bounds ({gridWidth}x{gridHeight}).");
                }

                if (!specialCoords.Add(tile.Coord))
                {
                    throw new InvalidLevelDataException(
                        $"Level '{levelId}' has duplicate specialTile coordinate {tile.Coord}.");
                }

                if (tile.Terrain == TerrainType.Obstacle)
                {
                    obstacleCoords.Add(tile.Coord);
                }

                _specialTiles.Add(tile);
            }

            if (objectiveType == ObjectiveType.Defense)
            {
                if (!defensePoint.HasValue)
                {
                    throw new InvalidLevelDataException(
                        $"Defense level '{levelId}' must specify a non-null defensePoint.");
                }

                if (targetTurns < 1 || targetTurns > maxTurnLimit)
                {
                    throw new InvalidLevelDataException(
                        $"Defense level '{levelId}' targetTurns ({targetTurns}) must be in [1, {maxTurnLimit}].");
                }
            }

            if (defensePoint.HasValue)
            {
                HexCoord dp = defensePoint.Value;
                if (!dp.IsInOddRBounds(gridWidth, gridHeight))
                {
                    throw new InvalidLevelDataException(
                        $"Level '{levelId}' defensePoint {dp} is out of bounds ({gridWidth}x{gridHeight}).");
                }

                if (obstacleCoords.Contains(dp))
                {
                    throw new InvalidLevelDataException(
                        $"Level '{levelId}' defensePoint {dp} cannot be placed on an Obstacle.");
                }
            }

            var spawnSet = new HashSet<HexCoord>();
            _playerSpawnTiles = new List<HexCoord>(playerSpawnTiles.Count);
            for (int i = 0; i < playerSpawnTiles.Count; i++)
            {
                HexCoord spawn = playerSpawnTiles[i];
                if (!spawn.IsInOddRBounds(gridWidth, gridHeight))
                {
                    throw new InvalidLevelDataException(
                        $"Level '{levelId}' playerSpawnTile {spawn} is out of bounds ({gridWidth}x{gridHeight}).");
                }

                spawn.ToOddR(out int spawnCol, out _);
                if (spawnCol < 0 || spawnCol >= HexGrid.MaxPlayerDeploymentDepth)
                {
                    throw new InvalidLevelDataException(
                        $"Level '{levelId}' playerSpawnTile {spawn} (col={spawnCol}) must lie within the first {HexGrid.MaxPlayerDeploymentDepth} deployment rows/lines.");
                }

                if (!spawnSet.Add(spawn))
                {
                    throw new InvalidLevelDataException(
                        $"Level '{levelId}' has duplicate playerSpawnTile coordinate {spawn}.");
                }

                if (obstacleCoords.Contains(spawn))
                {
                    throw new InvalidLevelDataException(
                        $"Level '{levelId}' playerSpawnTile {spawn} cannot be placed on an Obstacle.");
                }

                _playerSpawnTiles.Add(spawn);
            }

            var enemyIds = new HashSet<string>(StringComparer.Ordinal);
            var enemyCoords = new HashSet<HexCoord>();
            bool hasBoss = false;
            _enemies = new List<EnemySpawnDefinition>(enemies.Count);
            for (int i = 0; i < enemies.Count; i++)
            {
                EnemySpawnDefinition enemy = enemies[i];
                if (enemy == null)
                {
                    throw new InvalidLevelDataException($"Level '{levelId}' contains a null enemy definition.");
                }

                if (!enemyIds.Add(enemy.InstanceId))
                {
                    throw new InvalidLevelDataException(
                        $"Level '{levelId}' has duplicate enemy instanceId '{enemy.InstanceId}'.");
                }

                if (!enemy.SpawnCoord.IsInOddRBounds(gridWidth, gridHeight))
                {
                    throw new InvalidLevelDataException(
                        $"Level '{levelId}' enemy '{enemy.InstanceId}' at {enemy.SpawnCoord} is out of bounds ({gridWidth}x{gridHeight}).");
                }

                if (!enemyCoords.Add(enemy.SpawnCoord))
                {
                    throw new InvalidLevelDataException(
                        $"Level '{levelId}' has duplicate enemy spawn coordinate {enemy.SpawnCoord}.");
                }

                if (obstacleCoords.Contains(enemy.SpawnCoord))
                {
                    throw new InvalidLevelDataException(
                        $"Level '{levelId}' enemy '{enemy.InstanceId}' at {enemy.SpawnCoord} cannot spawn on an Obstacle.");
                }

                if (spawnSet.Contains(enemy.SpawnCoord))
                {
                    throw new InvalidLevelDataException(
                        $"Level '{levelId}' enemy '{enemy.InstanceId}' at {enemy.SpawnCoord} overlaps a playerSpawnTile.");
                }

                if (defensePoint.HasValue && defensePoint.Value == enemy.SpawnCoord)
                {
                    throw new InvalidLevelDataException(
                        $"Level '{levelId}' enemy '{enemy.InstanceId}' cannot start on defensePoint {enemy.SpawnCoord}.");
                }

                if (enemy.UnitClass == UnitClass.Boss)
                {
                    hasBoss = true;
                }

                _enemies.Add(enemy);
            }

            if (objectiveType == ObjectiveType.BossKill && !hasBoss)
            {
                throw new InvalidLevelDataException(
                    $"BossKill level '{levelId}' must contain at least one Boss unit.");
            }

            _schemaVersion = schemaVersion;
            _levelId = levelId.Trim();
            _levelIndex = levelIndex;
            _title = title.Trim();
            _gridWidth = gridWidth;
            _gridHeight = gridHeight;
            _maxSquadSlots = maxSquadSlots;
            _objectiveType = objectiveType;
            _targetTurns = targetTurns;
            _parTurns = parTurns;
            _maxTurnLimit = maxTurnLimit;
            _baseClearScore = baseClearScore;
            _defensePoint = defensePoint;
            _defenseObjective = defenseObjective;
        }

        public string SchemaVersion => _schemaVersion;
        public string LevelId => _levelId;
        public int LevelIndex => _levelIndex;
        public string Title => _title;
        public int GridWidth => _gridWidth;
        public int GridHeight => _gridHeight;
        public int MaxSquadSlots => _maxSquadSlots;
        public ObjectiveType ObjectiveType => _objectiveType;
        public int TargetTurns => _targetTurns;
        public int ParTurns => _parTurns;
        public int MaxTurnLimit => _maxTurnLimit;
        public int BaseClearScore => _baseClearScore;
        public HexCoord? DefensePoint => _defensePoint;
        public DefenseObjectiveDefinition DefenseObjective => _defenseObjective;
        public IReadOnlyList<HexCoord> PlayerSpawnTiles => _playerSpawnTiles;
        public IReadOnlyList<SpecialTileDefinition> SpecialTiles => _specialTiles;
        public IReadOnlyList<EnemySpawnDefinition> Enemies => _enemies;

        public bool IsInPlayerDeploymentZone(HexCoord coord)
        {
            if (!coord.IsInOddRBounds(_gridWidth, _gridHeight))
            {
                return false;
            }

            coord.ToOddR(out int col, out _);
            return col >= 0 && col < HexGrid.MaxPlayerDeploymentDepth;
        }

        public IReadOnlyDictionary<HexCoord, TerrainType> BuildSpecialTerrainMap()
        {
            var map = new Dictionary<HexCoord, TerrainType>(_specialTiles.Count);
            for (int i = 0; i < _specialTiles.Count; i++)
            {
                map[_specialTiles[i].Coord] = _specialTiles[i].Terrain;
            }

            return map;
        }
    }
}
