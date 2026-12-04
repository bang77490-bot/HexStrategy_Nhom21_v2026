using System;
using System.Collections.Generic;
using System.IO;
using HexStrategy.Core.Entities;
using HexStrategy.Core.Exceptions;
using HexStrategy.Core.Interfaces;
using Newtonsoft.Json.Linq;

namespace HexStrategy.Data
{
    public sealed class JsonLevelLoader : ILevelRepository
    {
        public const string SupportedSchemaVersion = "1.0";

        private readonly string _streamingAssetsRoot;

        public JsonLevelLoader(string streamingAssetsRoot)
        {
            if (string.IsNullOrWhiteSpace(streamingAssetsRoot))
            {
                throw new InvalidLevelDataException("StreamingAssets root path cannot be null or empty.");
            }

            _streamingAssetsRoot = streamingAssetsRoot;
        }

        public LevelDefinition LoadLevel(string levelId)
        {
            if (string.IsNullOrWhiteSpace(levelId) ||
                levelId.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 ||
                levelId.Contains(".."))
            {
                throw new InvalidLevelDataException($"Invalid levelId '{levelId}'.");
            }

            string filePath = Path.Combine(_streamingAssetsRoot, "levels", levelId + ".json");
            if (!File.Exists(filePath))
            {
                throw new InvalidLevelDataException($"Level file '{levelId}.json' not found at '{filePath}'.");
            }

            string json;
            try
            {
                json = File.ReadAllText(filePath);
            }
            catch (IOException ex)
            {
                throw new InvalidLevelDataException($"Failed to read level file '{filePath}'.", ex);
            }
            catch (UnauthorizedAccessException ex)
            {
                throw new InvalidLevelDataException($"Access denied reading level file '{filePath}'.", ex);
            }

            LevelDefinition level = ParseAndValidate(json, filePath);
            if (!string.Equals(level.LevelId, levelId, StringComparison.Ordinal))
            {
                throw new InvalidLevelDataException(
                    $"Level file '{filePath}' declares mismatched levelId '{level.LevelId}' (expected '{levelId}').");
            }

            return level;
        }

        public IReadOnlyList<LevelDefinition> LoadAllLevels()
        {
            string levelsDir = Path.Combine(_streamingAssetsRoot, "levels");
            if (!Directory.Exists(levelsDir))
            {
                throw new InvalidLevelDataException($"Levels directory not found at '{levelsDir}'.");
            }

            string[] files = Directory.GetFiles(levelsDir, "level_*.json", SearchOption.TopDirectoryOnly);
            if (files.Length == 0)
            {
                throw new InvalidLevelDataException($"No level_*.json files found in '{levelsDir}'.");
            }

            Array.Sort(files, StringComparer.OrdinalIgnoreCase);

            var levels = new List<LevelDefinition>(files.Length);
            var seenIds = new HashSet<string>(StringComparer.Ordinal);
            var seenIndices = new HashSet<int>();

            for (int i = 0; i < files.Length; i++)
            {
                string json;
                try
                {
                    json = File.ReadAllText(files[i]);
                }
                catch (IOException ex)
                {
                    throw new InvalidLevelDataException($"Failed to read level file '{files[i]}'.", ex);
                }
                catch (UnauthorizedAccessException ex)
                {
                    throw new InvalidLevelDataException($"Access denied reading level file '{files[i]}'.", ex);
                }

                LevelDefinition level = ParseAndValidate(json, files[i]);
                if (!seenIds.Add(level.LevelId))
                {
                    throw new InvalidLevelDataException($"Duplicate levelId '{level.LevelId}' found across level files.");
                }

                if (!seenIndices.Add(level.LevelIndex))
                {
                    throw new InvalidLevelDataException(
                        $"Duplicate levelIndex '{level.LevelIndex}' found across level files.");
                }

                levels.Add(level);
            }

            levels.Sort((a, b) => a.LevelIndex.CompareTo(b.LevelIndex));
            return levels;
        }

        public LevelDefinition ParseAndValidate(string json, string sourceName = "level.json")
        {
            Func<string, Exception> exFactory = msg => new InvalidLevelDataException(msg);

            JObject root = JsonValidationHelper.ParseRootObject(json, sourceName, exFactory);
            string schemaVersion = JsonValidationHelper.RequireString(root, "schemaVersion", sourceName, exFactory);
            if (!string.Equals(schemaVersion, SupportedSchemaVersion, StringComparison.Ordinal))
            {
                throw new InvalidLevelDataException(
                    $"Unsupported level schemaVersion '{schemaVersion}' in '{sourceName}' (expected '{SupportedSchemaVersion}').");
            }

            string levelId = JsonValidationHelper.RequireString(root, "levelId", sourceName, exFactory);
            int levelIndex = JsonValidationHelper.RequireInt(root, "levelIndex", sourceName, exFactory);
            string title = JsonValidationHelper.RequireString(root, "title", sourceName, exFactory);
            int gridWidth = JsonValidationHelper.RequireInt(root, "gridWidth", sourceName, exFactory);
            int gridHeight = JsonValidationHelper.RequireInt(root, "gridHeight", sourceName, exFactory);
            int maxSquadSlots = JsonValidationHelper.RequireInt(root, "maxSquadSlots", sourceName, exFactory);
            ObjectiveType objectiveType = JsonValidationHelper.RequireEnum<ObjectiveType>(
                root,
                "objectiveType",
                sourceName,
                exFactory);
            int targetTurns = JsonValidationHelper.RequireInt(root, "targetTurns", sourceName, exFactory);
            int parTurns = JsonValidationHelper.RequireInt(root, "parTurns", sourceName, exFactory);
            int maxTurnLimit = JsonValidationHelper.RequireInt(root, "maxTurnLimit", sourceName, exFactory);
            int baseClearScore = JsonValidationHelper.RequireInt(root, "baseClearScore", sourceName, exFactory);

            if (gridWidth < 5 || gridHeight < 5)
            {
                throw new InvalidLevelDataException(
                    $"Level '{levelId}' grid dimensions must be at least 5x5, got {gridWidth}x{gridHeight}.");
            }

            HexCoord? defensePoint = null;
            if (!root.TryGetValue("defensePoint", out JToken defenseToken))
            {
                throw new InvalidLevelDataException($"Level '{levelId}' is missing required property 'defensePoint'.");
            }

            if (defenseToken.Type != JTokenType.Null)
            {
                if (!(defenseToken is JObject defenseObj))
                {
                    throw new InvalidLevelDataException(
                        $"Level '{levelId}' defensePoint must be an object or null.");
                }

                defensePoint = JsonValidationHelper.RequireHexCoord(defenseObj, $"{sourceName}.defensePoint", exFactory);
            }

            DefenseObjectiveDefinition defenseObjective = null;
            if (root.TryGetValue("defenseObjective", out JToken defObjToken) && defObjToken.Type != JTokenType.Null)
            {
                if (!(defObjToken is JObject defObj))
                {
                    throw new InvalidLevelDataException(
                        $"Level '{levelId}' defenseObjective must be an object or null.");
                }

                string defCtx = $"{sourceName}.defenseObjective";
                defenseObjective = new DefenseObjectiveDefinition(
                    JsonValidationHelper.RequireString(defObj, "name", defCtx, exFactory),
                    JsonValidationHelper.RequireInt(defObj, "maxHp", defCtx, exFactory),
                    JsonValidationHelper.RequireInt(defObj, "def", defCtx, exFactory));
            }

            JArray spawnArray = JsonValidationHelper.RequireArray(root, "playerSpawnTiles", sourceName, exFactory);
            var playerSpawnTiles = new List<HexCoord>(spawnArray.Count);
            for (int i = 0; i < spawnArray.Count; i++)
            {
                if (!(spawnArray[i] is JObject spawnObj))
                {
                    throw new InvalidLevelDataException(
                        $"playerSpawnTiles[{i}] in '{sourceName}' must be a coordinate object.");
                }

                playerSpawnTiles.Add(JsonValidationHelper.RequireHexCoord(
                    spawnObj,
                    $"{sourceName}.playerSpawnTiles[{i}]",
                    exFactory));
            }

            JArray specialArray = JsonValidationHelper.RequireArray(root, "specialTiles", sourceName, exFactory);
            var specialTiles = new List<SpecialTileDefinition>(specialArray.Count);
            for (int i = 0; i < specialArray.Count; i++)
            {
                if (!(specialArray[i] is JObject tileObj))
                {
                    throw new InvalidLevelDataException(
                        $"specialTiles[{i}] in '{sourceName}' must be an object.");
                }

                string tileCtx = $"{sourceName}.specialTiles[{i}]";
                HexCoord coord = JsonValidationHelper.RequireHexCoord(tileObj, tileCtx, exFactory);
                TerrainType terrain = JsonValidationHelper.RequireEnum<TerrainType>(tileObj, "terrain", tileCtx, exFactory);
                specialTiles.Add(new SpecialTileDefinition(coord, terrain));
            }

            JArray enemyArray = JsonValidationHelper.RequireArray(root, "enemies", sourceName, exFactory);
            var enemies = new List<EnemySpawnDefinition>(enemyArray.Count);
            for (int i = 0; i < enemyArray.Count; i++)
            {
                if (!(enemyArray[i] is JObject enemyObj))
                {
                    throw new InvalidLevelDataException($"enemies[{i}] in '{sourceName}' must be an object.");
                }

                string enemyCtx = $"{sourceName}.enemies[{i}]";
                string instanceId = JsonValidationHelper.RequireString(enemyObj, "instanceId", enemyCtx, exFactory);
                UnitClass unitClass = JsonValidationHelper.RequireEnum<UnitClass>(enemyObj, "unitClass", enemyCtx, exFactory);
                AIType aiType = JsonValidationHelper.RequireEnum<AIType>(enemyObj, "aiType", enemyCtx, exFactory);
                HexCoord coord = JsonValidationHelper.RequireHexCoord(enemyObj, enemyCtx, exFactory);
                float statMultiplier = JsonValidationHelper.RequireFloat(enemyObj, "statMultiplier", enemyCtx, exFactory);

                enemies.Add(new EnemySpawnDefinition(instanceId, unitClass, aiType, coord, statMultiplier));
            }

            return new LevelDefinition(
                schemaVersion,
                levelId,
                levelIndex,
                title,
                gridWidth,
                gridHeight,
                maxSquadSlots,
                objectiveType,
                targetTurns,
                parTurns,
                maxTurnLimit,
                baseClearScore,
                defensePoint,
                playerSpawnTiles,
                specialTiles,
                enemies,
                defenseObjective);
        }
    }
}
