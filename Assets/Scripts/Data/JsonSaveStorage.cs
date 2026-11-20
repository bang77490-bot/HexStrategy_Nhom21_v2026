using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using HexStrategy.Core.Entities;
using HexStrategy.Core.Exceptions;
using HexStrategy.Core.Interfaces;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace HexStrategy.Data
{
    public sealed class JsonSaveStorage : ISaveStorage
    {
        public const string SupportedSchemaVersion = "1.0";
        public const int DefaultMaxHighScores = 10;

        private readonly string _persistentDataRoot;
        private readonly string _saveFilePath;
        private readonly string _highScoresFilePath;

        public JsonSaveStorage(string persistentDataRoot)
        {
            if (string.IsNullOrWhiteSpace(persistentDataRoot))
            {
                throw new SaveCorruptedException("Persistent data root path cannot be null or empty.");
            }

            _persistentDataRoot = persistentDataRoot;
            _saveFilePath = Path.Combine(_persistentDataRoot, "saves", "save_slot_1.json");
            _highScoresFilePath = Path.Combine(_persistentDataRoot, "highscores.json");
        }

        public bool HasSavedBattle()
        {
            return File.Exists(_saveFilePath);
        }

        public void SaveBattle(BattleSnapshot snapshot)
        {
            if (snapshot == null)
            {
                throw new SaveCorruptedException("Cannot save a null BattleSnapshot.");
            }

            var unitsArray = new JArray();
            for (int i = 0; i < snapshot.Units.Count; i++)
            {
                UnitSnapshot u = snapshot.Units[i];

                var skillsArray = new JArray();
                for (int s = 0; s < u.SkillStates.Count; s++)
                {
                    skillsArray.Add(new JObject
                    {
                        ["skillId"] = u.SkillStates[s].SkillId,
                        ["currentCooldown"] = u.SkillStates[s].CurrentCooldown,
                        ["usesUsed"] = u.SkillStates[s].UsesUsed
                    });
                }

                var buffsArray = new JArray();
                for (int b = 0; b < u.ActiveBuffs.Count; b++)
                {
                    buffsArray.Add(new JObject
                    {
                        ["buffType"] = u.ActiveBuffs[b].BuffType.ToString(),
                        ["damageReduction"] = u.ActiveBuffs[b].DamageReduction,
                        ["defenseBonus"] = u.ActiveBuffs[b].DefenseBonus,
                        ["attackBonusMultiplier"] = u.ActiveBuffs[b].AttackBonusMultiplier,
                        ["remainingRounds"] = u.ActiveBuffs[b].RemainingRounds,
                        ["consumeOnAttack"] = u.ActiveBuffs[b].ConsumeOnAttack,
                        ["remainingBlocks"] = u.ActiveBuffs[b].RemainingBlocks
                    });
                }

                unitsArray.Add(new JObject
                {
                    ["instanceId"] = u.InstanceId,
                    ["faction"] = u.Faction.ToString(),
                    ["unitClass"] = u.UnitClass.ToString(),
                    ["aiType"] = u.AIType.HasValue ? (JToken)u.AIType.Value.ToString() : JValue.CreateNull(),
                    ["position"] = new JObject
                    {
                        ["q"] = u.Position.Q,
                        ["r"] = u.Position.R
                    },
                    ["maxHp"] = u.MaxHp,
                    ["currentHp"] = u.CurrentHp,
                    ["atk"] = u.Atk,
                    ["def"] = u.Def,
                    ["movePoints"] = u.MovePoints,
                    ["remainingMovePoints"] = u.RemainingMovePoints,
                    ["hasMoved"] = u.HasMoved,
                    ["hasActed"] = u.HasActed,
                    ["isEnragedPhase"] = u.IsEnragedPhase,
                    ["skillStates"] = skillsArray,
                    ["activeBuffs"] = buffsArray
                });
            }

            var tacticalSkillsArray = new JArray();
            for (int i = 0; i < snapshot.PlayerTacticalSkillStates.Count; i++)
            {
                SkillStateSnapshot ts = snapshot.PlayerTacticalSkillStates[i];
                tacticalSkillsArray.Add(new JObject
                {
                    ["skillId"] = ts.SkillId,
                    ["currentCooldown"] = ts.CurrentCooldown,
                    ["usesUsed"] = ts.UsesUsed
                });
            }

            var deploymentArray = new JArray();
            for (int i = 0; i < snapshot.InitialSquadDeployment.Count; i++)
            {
                SquadSlotSelection slot = snapshot.InitialSquadDeployment[i];
                deploymentArray.Add(new JObject
                {
                    ["unitClass"] = slot.UnitClass.ToString(),
                    ["q"] = slot.SpawnCoord.Q,
                    ["r"] = slot.SpawnCoord.R
                });
            }

            var root = new JObject
            {
                ["schemaVersion"] = SupportedSchemaVersion,
                ["savedAt"] = snapshot.SavedAtUtc.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture),
                ["levelId"] = snapshot.LevelId,
                ["unlockedLevelIndex"] = snapshot.UnlockedLevelIndex,
                ["campaignTotalScore"] = snapshot.CampaignTotalScore,
                ["currentRound"] = snapshot.CurrentRound,
                ["currentPhase"] = snapshot.CurrentPhase.ToString(),
                ["battleMetrics"] = new JObject
                {
                    ["enemyKills"] = snapshot.BattleMetrics.EnemyKills,
                    ["flankCount"] = snapshot.BattleMetrics.FlankCount,
                    ["collisionCount"] = snapshot.BattleMetrics.CollisionCount
                },
                ["playerTacticalSkillStates"] = tacticalSkillsArray,
                ["initialSquadDeployment"] = deploymentArray,
                ["units"] = unitsArray
            };

            string json = root.ToString(Formatting.Indented);
            WriteFileAtomic(_saveFilePath, json);
        }

        public BattleSnapshot LoadBattle()
        {
            if (!File.Exists(_saveFilePath))
            {
                throw new SaveCorruptedException($"Save file not found at '{_saveFilePath}'.");
            }

            string json;
            try
            {
                json = File.ReadAllText(_saveFilePath);
            }
            catch (IOException ex)
            {
                throw new SaveCorruptedException($"Failed to read save file '{_saveFilePath}'.", ex);
            }
            catch (UnauthorizedAccessException ex)
            {
                throw new SaveCorruptedException($"Access denied reading save file '{_saveFilePath}'.", ex);
            }

            return ParseAndValidateBattleSnapshot(json, _saveFilePath);
        }

        public BattleSnapshot ParseAndValidateBattleSnapshot(string json, string sourceName = "save_slot_1.json")
        {
            Func<string, Exception> exFactory = msg => new SaveCorruptedException(msg);

            JObject root = JsonValidationHelper.ParseRootObject(json, sourceName, exFactory);
            string schemaVersion = JsonValidationHelper.RequireString(root, "schemaVersion", sourceName, exFactory);
            if (!string.Equals(schemaVersion, SupportedSchemaVersion, StringComparison.Ordinal))
            {
                throw new SaveCorruptedException(
                    $"Unsupported save schemaVersion '{schemaVersion}' in '{sourceName}' (expected '{SupportedSchemaVersion}').");
            }

            DateTime savedAtUtc = JsonValidationHelper.RequireUtcDateTime(root, "savedAt", sourceName, exFactory);
            string levelId = JsonValidationHelper.RequireString(root, "levelId", sourceName, exFactory);
            int unlockedLevelIndex = JsonValidationHelper.RequireInt(root, "unlockedLevelIndex", sourceName, exFactory);
            int campaignTotalScore = JsonValidationHelper.RequireInt(root, "campaignTotalScore", sourceName, exFactory);
            int currentRound = JsonValidationHelper.RequireInt(root, "currentRound", sourceName, exFactory);
            TurnPhase currentPhase = JsonValidationHelper.RequireEnum<TurnPhase>(
                root,
                "currentPhase",
                sourceName,
                exFactory);

            JObject metricsObj = JsonValidationHelper.RequireObject(root, "battleMetrics", sourceName, exFactory);
            var metrics = new BattleMetricsSnapshot(
                JsonValidationHelper.RequireInt(metricsObj, "enemyKills", $"{sourceName}.battleMetrics", exFactory),
                JsonValidationHelper.RequireInt(metricsObj, "flankCount", $"{sourceName}.battleMetrics", exFactory),
                JsonValidationHelper.RequireInt(metricsObj, "collisionCount", $"{sourceName}.battleMetrics", exFactory));

            JArray unitsArray = JsonValidationHelper.RequireArray(root, "units", sourceName, exFactory);
            var units = new List<UnitSnapshot>(unitsArray.Count);
            for (int i = 0; i < unitsArray.Count; i++)
            {
                if (!(unitsArray[i] is JObject uObj))
                {
                    throw new SaveCorruptedException($"units[{i}] in '{sourceName}' must be an object.");
                }

                string uCtx = $"{sourceName}.units[{i}]";
                string instanceId = JsonValidationHelper.RequireString(uObj, "instanceId", uCtx, exFactory);
                Faction faction = JsonValidationHelper.RequireEnum<Faction>(uObj, "faction", uCtx, exFactory);
                UnitClass unitClass = JsonValidationHelper.RequireEnum<UnitClass>(uObj, "unitClass", uCtx, exFactory);
                AIType? aiType = JsonValidationHelper.OptionalNullableEnum<AIType>(uObj, "aiType", uCtx, exFactory);
                JObject posObj = JsonValidationHelper.RequireObject(uObj, "position", uCtx, exFactory);
                HexCoord position = JsonValidationHelper.RequireHexCoord(posObj, $"{uCtx}.position", exFactory);

                int maxHp = JsonValidationHelper.RequireInt(uObj, "maxHp", uCtx, exFactory);
                int currentHp = JsonValidationHelper.RequireInt(uObj, "currentHp", uCtx, exFactory);
                int atk = JsonValidationHelper.RequireInt(uObj, "atk", uCtx, exFactory);
                int def = JsonValidationHelper.RequireInt(uObj, "def", uCtx, exFactory);
                int movePoints = JsonValidationHelper.RequireInt(uObj, "movePoints", uCtx, exFactory);
                int remainingMovePoints = JsonValidationHelper.RequireInt(uObj, "remainingMovePoints", uCtx, exFactory);
                bool hasMoved = JsonValidationHelper.RequireBool(uObj, "hasMoved", uCtx, exFactory);
                bool hasActed = JsonValidationHelper.RequireBool(uObj, "hasActed", uCtx, exFactory);
                bool isEnragedPhase = JsonValidationHelper.RequireBool(uObj, "isEnragedPhase", uCtx, exFactory);

                JArray skillArray = JsonValidationHelper.RequireArray(uObj, "skillStates", uCtx, exFactory);
                var skillStates = new List<SkillStateSnapshot>(skillArray.Count);
                for (int s = 0; s < skillArray.Count; s++)
                {
                    if (!(skillArray[s] is JObject sObj))
                    {
                        throw new SaveCorruptedException($"{uCtx}.skillStates[{s}] must be an object.");
                    }

                    string sCtx = $"{uCtx}.skillStates[{s}]";
                    skillStates.Add(new SkillStateSnapshot(
                        JsonValidationHelper.RequireString(sObj, "skillId", sCtx, exFactory),
                        JsonValidationHelper.RequireInt(sObj, "currentCooldown", sCtx, exFactory),
                        JsonValidationHelper.OptionalInt(sObj, "usesUsed", 0, sCtx, exFactory)));
                }

                JArray buffArray = JsonValidationHelper.RequireArray(uObj, "activeBuffs", uCtx, exFactory);
                var activeBuffs = new List<BuffStateSnapshot>(buffArray.Count);
                for (int b = 0; b < buffArray.Count; b++)
                {
                    if (!(buffArray[b] is JObject bObj))
                    {
                        throw new SaveCorruptedException($"{uCtx}.activeBuffs[{b}] must be an object.");
                    }

                    string bCtx = $"{uCtx}.activeBuffs[{b}]";
                    BuffType buffType = JsonValidationHelper.RequireEnum<BuffType>(bObj, "buffType", bCtx, exFactory);
                    int defaultBlocks = buffType == BuffType.DamageImmunity ? 1 : 0;
                    activeBuffs.Add(new BuffStateSnapshot(
                        buffType,
                        JsonValidationHelper.RequireFloat(bObj, "damageReduction", bCtx, exFactory),
                        JsonValidationHelper.RequireInt(bObj, "remainingRounds", bCtx, exFactory),
                        JsonValidationHelper.OptionalInt(bObj, "defenseBonus", 0, bCtx, exFactory),
                        JsonValidationHelper.OptionalFloat(bObj, "attackBonusMultiplier", 0f, bCtx, exFactory),
                        JsonValidationHelper.OptionalBool(bObj, "consumeOnAttack", false, bCtx, exFactory),
                        JsonValidationHelper.OptionalInt(bObj, "remainingBlocks", defaultBlocks, bCtx, exFactory)));
                }

                units.Add(new UnitSnapshot(
                    instanceId,
                    faction,
                    unitClass,
                    aiType,
                    position,
                    maxHp,
                    currentHp,
                    atk,
                    def,
                    movePoints,
                    remainingMovePoints,
                    hasMoved,
                    hasActed,
                    isEnragedPhase,
                    skillStates,
                    activeBuffs));
            }

            var playerTacticalSkillStates = new List<SkillStateSnapshot>();
            if (root.TryGetValue("playerTacticalSkillStates", out JToken tacticalToken) && tacticalToken.Type != JTokenType.Null)
            {
                if (!(tacticalToken is JArray tacticalArr))
                {
                    throw new SaveCorruptedException($"'playerTacticalSkillStates' in '{sourceName}' must be an array.");
                }

                for (int i = 0; i < tacticalArr.Count; i++)
                {
                    if (!(tacticalArr[i] is JObject tsObj))
                    {
                        throw new SaveCorruptedException($"playerTacticalSkillStates[{i}] in '{sourceName}' must be an object.");
                    }

                    string tsCtx = $"{sourceName}.playerTacticalSkillStates[{i}]";
                    playerTacticalSkillStates.Add(new SkillStateSnapshot(
                        JsonValidationHelper.RequireString(tsObj, "skillId", tsCtx, exFactory),
                        JsonValidationHelper.RequireInt(tsObj, "currentCooldown", tsCtx, exFactory),
                        JsonValidationHelper.OptionalInt(tsObj, "usesUsed", 0, tsCtx, exFactory)));
                }
            }

            var initialSquadDeployment = new List<SquadSlotSelection>();
            if (root.TryGetValue("initialSquadDeployment", out JToken deployToken) && deployToken.Type != JTokenType.Null)
            {
                if (!(deployToken is JArray deployArr))
                {
                    throw new SaveCorruptedException($"'initialSquadDeployment' in '{sourceName}' must be an array.");
                }

                for (int i = 0; i < deployArr.Count; i++)
                {
                    if (!(deployArr[i] is JObject dObj))
                    {
                        throw new SaveCorruptedException($"initialSquadDeployment[{i}] in '{sourceName}' must be an object.");
                    }

                    string dCtx = $"{sourceName}.initialSquadDeployment[{i}]";
                    UnitClass unitClass = JsonValidationHelper.RequireEnum<UnitClass>(dObj, "unitClass", dCtx, exFactory);
                    HexCoord coord = JsonValidationHelper.RequireHexCoord(dObj, dCtx, exFactory);
                    initialSquadDeployment.Add(new SquadSlotSelection(unitClass, coord));
                }
            }

            return new BattleSnapshot(
                schemaVersion,
                savedAtUtc,
                levelId,
                unlockedLevelIndex,
                campaignTotalScore,
                currentRound,
                currentPhase,
                metrics,
                units,
                playerTacticalSkillStates,
                initialSquadDeployment);
        }

        public void SaveHighScores(IReadOnlyList<HighScoreEntry> entries)
        {
            if (entries == null)
            {
                throw new SaveCorruptedException("Cannot save a null high score entries list.");
            }

            var entriesArray = new JArray();
            for (int i = 0; i < entries.Count; i++)
            {
                HighScoreEntry entry = entries[i];
                if (entry == null)
                {
                    throw new SaveCorruptedException($"HighScore entries list contains null at index {i}.");
                }

                entriesArray.Add(new JObject
                {
                    ["playerName"] = entry.PlayerName,
                    ["levelId"] = entry.LevelId,
                    ["score"] = entry.Score,
                    ["turnsUsed"] = entry.TurnsUsed,
                    ["survivingUnits"] = entry.SurvivingUnits,
                    ["achievedAt"] = entry.AchievedAtUtc.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture)
                });
            }

            var root = new JObject
            {
                ["schemaVersion"] = SupportedSchemaVersion,
                ["maxEntries"] = DefaultMaxHighScores,
                ["entries"] = entriesArray
            };

            string json = root.ToString(Formatting.Indented);
            WriteFileAtomic(_highScoresFilePath, json);
        }

        public IReadOnlyList<HighScoreEntry> LoadHighScores()
        {
            if (!File.Exists(_highScoresFilePath))
            {
                return Array.Empty<HighScoreEntry>();
            }

            string json;
            try
            {
                json = File.ReadAllText(_highScoresFilePath);
            }
            catch (IOException ex)
            {
                throw new SaveCorruptedException($"Failed to read high scores file '{_highScoresFilePath}'.", ex);
            }
            catch (UnauthorizedAccessException ex)
            {
                throw new SaveCorruptedException($"Access denied reading high scores file '{_highScoresFilePath}'.", ex);
            }

            return ParseAndValidateHighScores(json, _highScoresFilePath);
        }

        public IReadOnlyList<HighScoreEntry> ParseAndValidateHighScores(string json, string sourceName = "highscores.json")
        {
            Func<string, Exception> exFactory = msg => new SaveCorruptedException(msg);

            JObject root = JsonValidationHelper.ParseRootObject(json, sourceName, exFactory);
            string schemaVersion = JsonValidationHelper.RequireString(root, "schemaVersion", sourceName, exFactory);
            if (!string.Equals(schemaVersion, SupportedSchemaVersion, StringComparison.Ordinal))
            {
                throw new SaveCorruptedException(
                    $"Unsupported highscores schemaVersion '{schemaVersion}' in '{sourceName}' (expected '{SupportedSchemaVersion}').");
            }

            int maxEntries = JsonValidationHelper.RequireInt(root, "maxEntries", sourceName, exFactory);
            if (maxEntries < 1)
            {
                throw new SaveCorruptedException(
                    $"Highscores maxEntries must be >= 1 in '{sourceName}', got {maxEntries}.");
            }

            JArray entriesArray = JsonValidationHelper.RequireArray(root, "entries", sourceName, exFactory);
            var entries = new List<HighScoreEntry>(entriesArray.Count);
            for (int i = 0; i < entriesArray.Count; i++)
            {
                if (!(entriesArray[i] is JObject entryObj))
                {
                    throw new SaveCorruptedException($"entries[{i}] in '{sourceName}' must be an object.");
                }

                string ctx = $"{sourceName}.entries[{i}]";
                entries.Add(new HighScoreEntry(
                    JsonValidationHelper.RequireString(entryObj, "playerName", ctx, exFactory),
                    JsonValidationHelper.RequireString(entryObj, "levelId", ctx, exFactory),
                    JsonValidationHelper.RequireInt(entryObj, "score", ctx, exFactory),
                    JsonValidationHelper.RequireInt(entryObj, "turnsUsed", ctx, exFactory),
                    JsonValidationHelper.RequireInt(entryObj, "survivingUnits", ctx, exFactory),
                    JsonValidationHelper.RequireUtcDateTime(entryObj, "achievedAt", ctx, exFactory)));
            }

            return entries;
        }

        private static void WriteFileAtomic(string targetPath, string content)
        {
            string tempPath = targetPath + ".tmp";
            try
            {
                string directory = Path.GetDirectoryName(targetPath);
                if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                File.WriteAllText(tempPath, content);
                if (File.Exists(targetPath))
                {
                    File.Replace(tempPath, targetPath, destinationBackupFileName: null);
                }
                else
                {
                    File.Move(tempPath, targetPath);
                }
            }
            catch (IOException ex)
            {
                CleanupTempFile(tempPath);
                throw new SaveCorruptedException($"Failed to write file atomically to '{targetPath}'.", ex);
            }
            catch (UnauthorizedAccessException ex)
            {
                CleanupTempFile(tempPath);
                throw new SaveCorruptedException($"Access denied writing file to '{targetPath}'.", ex);
            }
        }

        private static void CleanupTempFile(string tempPath)
        {
            if (File.Exists(tempPath))
            {
                try
                {
                    File.Delete(tempPath);
                }
                catch (IOException ex)
                {
                    throw new SaveCorruptedException($"Failed to clean up temporary file '{tempPath}'.", ex);
                }
            }
        }
    }
}
