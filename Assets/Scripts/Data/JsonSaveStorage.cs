using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using HexStrategy.Core.Entities;
using HexStrategy.Core.Exceptions;
using HexStrategy.Core.Interfaces;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace HexStrategy.Data
{
    public sealed class JsonSaveStorage : ISaveSlotStorage, ICampaignProfileStorage
    {
        public const string SupportedSchemaVersion = "1.0";
        public const string HighScoresV2SchemaVersion = "2.0";
        public const int DefaultMaxHighScores = 10;
        public const int DefaultMaxSaveSlots = 5;
        public const int MaxSaveNameLength = 40;

        private readonly string _persistentDataRoot;
        private readonly string _savesDirectory;
        private readonly string _highScoresFilePath;
        private readonly string _campaignProfileFilePath;

        public JsonSaveStorage(string persistentDataRoot)
        {
            if (string.IsNullOrWhiteSpace(persistentDataRoot))
            {
                throw new SaveCorruptedException("Persistent data root path cannot be null or empty.");
            }

            _persistentDataRoot = persistentDataRoot;
            _savesDirectory = Path.Combine(_persistentDataRoot, "saves");
            _highScoresFilePath = Path.Combine(_persistentDataRoot, "highscores.json");
            _campaignProfileFilePath = Path.Combine(_persistentDataRoot, "campaign_profile.json");
        }

        public int MaxSaveSlots => DefaultMaxSaveSlots;

        public string GetSlotFilePath(int slotIndex)
        {
            ValidateSlotIndex(slotIndex);
            return Path.Combine(_savesDirectory, $"save_slot_{slotIndex}.json");
        }

        public static int ExtractLevelNumber(string levelId)
        {
            if (string.IsNullOrWhiteSpace(levelId))
            {
                return 0;
            }

            int end = levelId.Length - 1;
            while (end >= 0 && !char.IsDigit(levelId[end]))
            {
                end--;
            }

            if (end < 0)
            {
                return 0;
            }

            int start = end;
            while (start > 0 && char.IsDigit(levelId[start - 1]))
            {
                start--;
            }

            string digits = levelId.Substring(start, end - start + 1);
            return int.TryParse(digits, NumberStyles.Integer, CultureInfo.InvariantCulture, out int num) && num > 0
                ? num
                : 0;
        }

        public static string FormatDefaultSaveName(string levelId, int currentRound)
        {
            int safeRound = currentRound > 0 ? currentRound : 1;
            int levelNum = ExtractLevelNumber(levelId);
            return levelNum > 0
                ? $"Màn {levelNum} - Lượt {safeRound}"
                : $"{(string.IsNullOrWhiteSpace(levelId) ? "Trận đấu" : levelId.Trim())} - Lượt {safeRound}";
        }

        public static string NormalizeSaveName(string rawName, string levelId, int currentRound)
        {
            if (string.IsNullOrWhiteSpace(rawName))
            {
                return FormatDefaultSaveName(levelId, currentRound);
            }

            var sb = new StringBuilder(rawName.Length);
            bool previousWasSpace = false;
            for (int i = 0; i < rawName.Length; i++)
            {
                char ch = rawName[i];
                if (char.IsControl(ch) || char.IsWhiteSpace(ch))
                {
                    if (!previousWasSpace && sb.Length > 0)
                    {
                        sb.Append(' ');
                        previousWasSpace = true;
                    }
                }
                else
                {
                    sb.Append(ch);
                    previousWasSpace = false;
                }
            }

            string cleaned = sb.ToString().Trim();
            if (string.IsNullOrEmpty(cleaned))
            {
                return FormatDefaultSaveName(levelId, currentRound);
            }

            if (cleaned.Length > MaxSaveNameLength)
            {
                cleaned = cleaned.Substring(0, MaxSaveNameLength).TrimEnd();
            }

            return string.IsNullOrEmpty(cleaned)
                ? FormatDefaultSaveName(levelId, currentRound)
                : cleaned;
        }

        public bool HasSavedBattle()
        {
            for (int slot = 1; slot <= DefaultMaxSaveSlots; slot++)
            {
                if (File.Exists(GetSlotFilePath(slot)))
                {
                    return true;
                }
            }

            return false;
        }

        public int FindFirstEmptySlot()
        {
            for (int slot = 1; slot <= DefaultMaxSaveSlots; slot++)
            {
                if (!File.Exists(GetSlotFilePath(slot)))
                {
                    return slot;
                }
            }

            return -1;
        }

        public bool AreAllSlotsFull()
        {
            return FindFirstEmptySlot() < 0;
        }

        public IReadOnlyList<SaveSlotInfo> GetSaveSlots()
        {
            var result = new List<SaveSlotInfo>(DefaultMaxSaveSlots);
            for (int slot = 1; slot <= DefaultMaxSaveSlots; slot++)
            {
                result.Add(GetSaveSlotInfo(slot));
            }

            return result;
        }

        public SaveSlotInfo GetSaveSlotInfo(int slotIndex)
        {
            ValidateSlotIndex(slotIndex);
            string slotPath = GetSlotFilePath(slotIndex);
            if (!File.Exists(slotPath))
            {
                return SaveSlotInfo.CreateEmpty(slotIndex);
            }

            try
            {
                string json = File.ReadAllText(slotPath);
                BattleSnapshot snapshot = ParseAndValidateBattleSlot(
                    json,
                    slotPath,
                    out string saveName);

                return BuildSlotInfo(slotIndex, saveName, snapshot);
            }
            catch (SaveCorruptedException ex)
            {
                return SaveSlotInfo.CreateCorrupted(slotIndex, ex.Message);
            }
            catch (IOException ex)
            {
                return SaveSlotInfo.CreateCorrupted(slotIndex, $"Failed to read save slot {slotIndex}: {ex.Message}");
            }
            catch (UnauthorizedAccessException ex)
            {
                return SaveSlotInfo.CreateCorrupted(slotIndex, $"Access denied reading save slot {slotIndex}: {ex.Message}");
            }
        }

        public void SaveBattle(BattleSnapshot snapshot)
        {
            SaveBattleToSlot(1, snapshot, saveName: null);
        }

        public SaveSlotInfo SaveBattleToSlot(int slotIndex, BattleSnapshot snapshot, string saveName = null)
        {
            ValidateSlotIndex(slotIndex);
            if (snapshot == null)
            {
                throw new SaveCorruptedException("Cannot save a null BattleSnapshot.");
            }

            string normalizedName = NormalizeSaveName(saveName, snapshot.LevelId, snapshot.CurrentRound);
            string json = SerializeBattleSnapshot(snapshot, normalizedName);
            WriteFileAtomic(GetSlotFilePath(slotIndex), json);
            return BuildSlotInfo(slotIndex, normalizedName, snapshot);
        }

        public BattleSnapshot LoadBattle()
        {
            return LoadBattleFromSlot(1);
        }

        public BattleSnapshot LoadBattleFromSlot(int slotIndex)
        {
            ValidateSlotIndex(slotIndex);
            string slotPath = GetSlotFilePath(slotIndex);
            if (!File.Exists(slotPath))
            {
                throw new SaveCorruptedException($"Save file not found at '{slotPath}'.");
            }

            string json;
            try
            {
                json = File.ReadAllText(slotPath);
            }
            catch (IOException ex)
            {
                throw new SaveCorruptedException($"Failed to read save file '{slotPath}'.", ex);
            }
            catch (UnauthorizedAccessException ex)
            {
                throw new SaveCorruptedException($"Access denied reading save file '{slotPath}'.", ex);
            }

            return ParseAndValidateBattleSlot(json, slotPath, out _);
        }

        public void DeleteSaveSlot(int slotIndex)
        {
            ValidateSlotIndex(slotIndex);
            string slotPath = GetSlotFilePath(slotIndex);
            string tempPath = slotPath + ".tmp";

            try
            {
                if (File.Exists(slotPath))
                {
                    File.Delete(slotPath);
                }

                if (File.Exists(tempPath))
                {
                    File.Delete(tempPath);
                }
            }
            catch (IOException ex)
            {
                throw new SaveCorruptedException($"Failed to delete save file '{slotPath}'.", ex);
            }
            catch (UnauthorizedAccessException ex)
            {
                throw new SaveCorruptedException($"Access denied deleting save file '{slotPath}'.", ex);
            }
        }

        public SaveSlotInfo DeleteAndSaveBattleToSlot(int slotIndexToDelete, BattleSnapshot snapshot, string saveName = null)
        {
            ValidateSlotIndex(slotIndexToDelete);
            if (snapshot == null)
            {
                throw new SaveCorruptedException("Cannot save a null BattleSnapshot.");
            }

            // Prepare & validate serialized payload before permanently deleting the old slot file
            string normalizedName = NormalizeSaveName(saveName, snapshot.LevelId, snapshot.CurrentRound);
            string json = SerializeBattleSnapshot(snapshot, normalizedName);

            DeleteSaveSlot(slotIndexToDelete);
            WriteFileAtomic(GetSlotFilePath(slotIndexToDelete), json);
            return BuildSlotInfo(slotIndexToDelete, normalizedName, snapshot);
        }

        private static string SerializeBattleSnapshot(BattleSnapshot snapshot, string normalizedSaveName)
        {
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
                    ["pendingMpPenalty"] = u.PendingMpPenalty,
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
                ["saveName"] = normalizedSaveName,
                ["playerName"] = snapshot.PlayerName,
                ["savedAt"] = snapshot.SavedAtUtc.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture),
                ["levelId"] = snapshot.LevelId,
                ["unlockedLevelIndex"] = snapshot.UnlockedLevelIndex,
                ["campaignTotalScore"] = snapshot.CampaignTotalScore,
                ["currentRound"] = snapshot.CurrentRound,
                ["currentPhase"] = snapshot.CurrentPhase.ToString(),
                ["difficulty"] = snapshot.Difficulty.ToString(),
                ["battleMetrics"] = new JObject
                {
                    ["enemyKills"] = snapshot.BattleMetrics.EnemyKills,
                    ["flankCount"] = snapshot.BattleMetrics.FlankCount
                },
                ["playerTacticalSkillStates"] = tacticalSkillsArray,
                ["initialSquadDeployment"] = deploymentArray,
                ["units"] = unitsArray
            };

            if (snapshot.DefenseStructure != null)
            {
                root["defenseStructure"] = new JObject
                {
                    ["id"] = snapshot.DefenseStructure.Id,
                    ["displayName"] = snapshot.DefenseStructure.DisplayName,
                    ["q"] = snapshot.DefenseStructure.Position.Q,
                    ["r"] = snapshot.DefenseStructure.Position.R,
                    ["maxHp"] = snapshot.DefenseStructure.MaxHp,
                    ["currentHp"] = snapshot.DefenseStructure.CurrentHp,
                    ["def"] = snapshot.DefenseStructure.Def
                };
            }

            return root.ToString(Formatting.Indented);
        }

        private static SaveSlotInfo BuildSlotInfo(int slotIndex, string saveName, BattleSnapshot snapshot)
        {
            int alivePlayers = 0;
            int aliveEnemies = 0;
            for (int i = 0; i < snapshot.Units.Count; i++)
            {
                UnitSnapshot u = snapshot.Units[i];
                if (u.CurrentHp <= 0)
                {
                    continue;
                }

                if (u.Faction == Faction.Player)
                {
                    alivePlayers++;
                }
                else
                {
                    aliveEnemies++;
                }
            }

            return SaveSlotInfo.CreateValid(
                slotIndex,
                saveName,
                snapshot.LevelId,
                ExtractLevelNumber(snapshot.LevelId),
                snapshot.CurrentRound,
                snapshot.SavedAtUtc,
                alivePlayers,
                aliveEnemies,
                snapshot.PlayerName);
        }

        private static void ValidateSlotIndex(int slotIndex)
        {
            if (slotIndex < 1 || slotIndex > DefaultMaxSaveSlots)
            {
                throw new SaveCorruptedException(
                    $"Invalid save slot index {slotIndex}; expected a slot between 1 and {DefaultMaxSaveSlots}.");
            }
        }

        public BattleSnapshot ParseAndValidateBattleSnapshot(string json, string sourceName = "save_slot_1.json")
        {
            return ParseAndValidateBattleSlot(json, sourceName, out _);
        }

        public BattleSnapshot ParseAndValidateBattleSlot(string json, string sourceName, out string saveName)
        {
            Func<string, Exception> exFactory = msg => new SaveCorruptedException(msg);

            JObject root = JsonValidationHelper.ParseRootObject(json, sourceName, exFactory);
            string schemaVersion = JsonValidationHelper.RequireString(root, "schemaVersion", sourceName, exFactory);
            if (!string.Equals(schemaVersion, SupportedSchemaVersion, StringComparison.Ordinal))
            {
                throw new SaveCorruptedException(
                    $"Unsupported save schemaVersion '{schemaVersion}' in '{sourceName}' (expected '{SupportedSchemaVersion}').");
            }

            string rawSaveName = JsonValidationHelper.OptionalString(root, "saveName", null, sourceName, exFactory);
            string rawPlayerName = JsonValidationHelper.OptionalString(root, "playerName", CampaignProfile.DefaultPlayerName, sourceName, exFactory);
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

            saveName = NormalizeSaveName(rawSaveName, levelId, currentRound);

            JObject metricsObj = JsonValidationHelper.RequireObject(root, "battleMetrics", sourceName, exFactory);
            var metrics = new BattleMetricsSnapshot(
                JsonValidationHelper.RequireInt(metricsObj, "enemyKills", $"{sourceName}.battleMetrics", exFactory),
                JsonValidationHelper.RequireInt(metricsObj, "flankCount", $"{sourceName}.battleMetrics", exFactory));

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
                int pendingMpPenalty = JsonValidationHelper.OptionalInt(uObj, "pendingMpPenalty", 0, uCtx, exFactory);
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
                    string rawBuffType = JsonValidationHelper.RequireString(bObj, "buffType", bCtx, exFactory);
                    if (string.Equals(rawBuffType, "MovePenalty", StringComparison.Ordinal))
                    {
                        int legacyPenalty = JsonValidationHelper.OptionalInt(bObj, "movePointsPenalty", 0, bCtx, exFactory);
                        bool legacyPending = JsonValidationHelper.OptionalBool(bObj, "pendingNextTurn", false, bCtx, exFactory);
                        if (legacyPenalty < 0)
                        {
                            throw new SaveCorruptedException($"{bCtx}.movePointsPenalty cannot be negative.");
                        }

                        if (legacyPending && legacyPenalty > 0)
                        {
                            pendingMpPenalty = Math.Max(pendingMpPenalty, legacyPenalty);
                        }

                        continue;
                    }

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
                    activeBuffs,
                    pendingMpPenalty));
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
                initialSquadDeployment,
                rawPlayerName,
                ParseOptionalDifficulty(root, sourceName, exFactory),
                ParseOptionalDefenseStructureSnapshot(root, sourceName, exFactory));
        }

        private static DifficultyLevel ParseOptionalDifficulty(
            JObject root,
            string context,
            Func<string, Exception> exFactory)
        {
            if (root == null || !root.TryGetValue("difficulty", out JToken token) || token.Type == JTokenType.Null)
            {
                return DifficultyLevel.Normal;
            }

            if (token.Type != JTokenType.String)
            {
                throw exFactory($"Property 'difficulty' in {context} must be a string.");
            }

            return JsonValidationHelper.ParseStrictEnum<DifficultyLevel>(
                token.Value<string>(),
                $"{context}.difficulty",
                exFactory);
        }

        private static DefenseStructureSnapshot ParseOptionalDefenseStructureSnapshot(
            JObject root,
            string sourceName,
            Func<string, Exception> exFactory)
        {
            if (root == null || !root.TryGetValue("defenseStructure", out JToken token) || token.Type == JTokenType.Null)
            {
                return null;
            }

            if (!(token is JObject obj))
            {
                throw new SaveCorruptedException($"'defenseStructure' in '{sourceName}' must be an object.");
            }

            string ctx = $"{sourceName}.defenseStructure";
            return new DefenseStructureSnapshot(
                JsonValidationHelper.RequireString(obj, "id", ctx, exFactory),
                JsonValidationHelper.RequireString(obj, "displayName", ctx, exFactory),
                JsonValidationHelper.RequireHexCoord(obj, ctx, exFactory),
                JsonValidationHelper.RequireInt(obj, "maxHp", ctx, exFactory),
                JsonValidationHelper.RequireInt(obj, "currentHp", ctx, exFactory),
                JsonValidationHelper.RequireInt(obj, "def", ctx, exFactory));
        }

        public void SaveCampaignProfile(CampaignProfile profile)
        {
            if (profile == null)
            {
                throw new SaveCorruptedException("Cannot save a null CampaignProfile.");
            }

            var root = new JObject
            {
                ["schemaVersion"] = SupportedSchemaVersion,
                ["playerName"] = profile.PlayerName,
                ["unlockedLevelIndex"] = profile.UnlockedLevelIndex,
                ["difficulty"] = profile.Difficulty.ToString(),
                ["hasCompletedSquadPrepTutorial"] = profile.HasCompletedSquadPrepTutorial,
                ["hasCompletedBattleTutorial"] = profile.HasCompletedBattleTutorial
            };

            string json = root.ToString(Formatting.Indented);
            WriteFileAtomic(_campaignProfileFilePath, json);
        }

        public CampaignProfile LoadCampaignProfile()
        {
            if (!File.Exists(_campaignProfileFilePath))
            {
                return new CampaignProfile();
            }

            string json;
            try
            {
                json = File.ReadAllText(_campaignProfileFilePath);
            }
            catch (IOException ex)
            {
                throw new SaveCorruptedException($"Failed to read campaign profile file '{_campaignProfileFilePath}'.", ex);
            }
            catch (UnauthorizedAccessException ex)
            {
                throw new SaveCorruptedException($"Access denied reading campaign profile file '{_campaignProfileFilePath}'.", ex);
            }

            return ParseAndValidateCampaignProfile(json, _campaignProfileFilePath);
        }

        public CampaignProfile ParseAndValidateCampaignProfile(string json, string sourceName = "campaign_profile.json")
        {
            Func<string, Exception> exFactory = msg => new SaveCorruptedException(msg);

            JObject root = JsonValidationHelper.ParseRootObject(json, sourceName, exFactory);
            string schemaVersion = JsonValidationHelper.RequireString(root, "schemaVersion", sourceName, exFactory);
            if (!string.Equals(schemaVersion, SupportedSchemaVersion, StringComparison.Ordinal))
            {
                throw new SaveCorruptedException(
                    $"Unsupported campaign profile schemaVersion '{schemaVersion}' in '{sourceName}' (expected '{SupportedSchemaVersion}').");
            }

            string playerName = JsonValidationHelper.RequireString(root, "playerName", sourceName, exFactory);
            int unlockedLevelIndex = JsonValidationHelper.RequireInt(root, "unlockedLevelIndex", sourceName, exFactory);
            DifficultyLevel difficulty = ParseOptionalDifficulty(root, sourceName, exFactory);
            bool completedSquadTutorial = JsonValidationHelper.OptionalBool(
                root,
                "hasCompletedSquadPrepTutorial",
                false,
                sourceName,
                exFactory);
            bool completedBattleTutorial = JsonValidationHelper.OptionalBool(
                root,
                "hasCompletedBattleTutorial",
                false,
                sourceName,
                exFactory);

            return new CampaignProfile(
                playerName,
                unlockedLevelIndex,
                difficulty,
                completedSquadTutorial,
                completedBattleTutorial);
        }

        public void SaveHighScores(IReadOnlyList<HighScoreEntry> entries)
        {
            if (entries == null)
            {
                throw new SaveCorruptedException("Cannot save a null high score entries list.");
            }

            var levelsObj = new JObject();
            var grouped = new SortedDictionary<string, JArray>(StringComparer.OrdinalIgnoreCase);
            for (int levelIdx = CampaignProfile.MinLevelIndex; levelIdx <= CampaignProfile.MaxLevelIndex; levelIdx++)
            {
                grouped[$"level_{levelIdx:D2}"] = new JArray();
            }

            for (int i = 0; i < entries.Count; i++)
            {
                HighScoreEntry entry = entries[i];
                if (entry == null)
                {
                    throw new SaveCorruptedException($"HighScore entries list contains null at index {i}.");
                }

                if (!grouped.TryGetValue(entry.LevelId, out JArray arr))
                {
                    arr = new JArray();
                    grouped[entry.LevelId] = arr;
                }

                arr.Add(SerializeHighScoreEntry(entry));
            }

            foreach (KeyValuePair<string, JArray> kv in grouped)
            {
                levelsObj[kv.Key] = kv.Value;
            }

            var root = new JObject
            {
                ["schemaVersion"] = HighScoresV2SchemaVersion,
                ["maxEntriesPerLevel"] = DefaultMaxHighScores,
                ["levels"] = levelsObj
            };

            string json = root.ToString(Formatting.Indented);
            WriteFileAtomic(_highScoresFilePath, json);
        }

        private static JObject SerializeHighScoreEntry(HighScoreEntry entry)
        {
            return new JObject
            {
                ["playerName"] = entry.PlayerName,
                ["levelId"] = entry.LevelId,
                ["score"] = entry.Score,
                ["turnsUsed"] = entry.TurnsUsed,
                ["survivingUnits"] = entry.SurvivingUnits,
                ["achievedAt"] = entry.AchievedAtUtc.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture),
                ["difficulty"] = entry.Difficulty.ToString()
            };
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

            if (string.Equals(schemaVersion, HighScoresV2SchemaVersion, StringComparison.Ordinal))
            {
                int maxPerLevel = JsonValidationHelper.RequireInt(root, "maxEntriesPerLevel", sourceName, exFactory);
                if (maxPerLevel < 1)
                {
                    throw new SaveCorruptedException(
                        $"Highscores maxEntriesPerLevel must be >= 1 in '{sourceName}', got {maxPerLevel}.");
                }

                JObject levelsObj = JsonValidationHelper.RequireObject(root, "levels", sourceName, exFactory);
                var allEntries = new List<HighScoreEntry>();
                foreach (JProperty levelProp in levelsObj.Properties())
                {
                    if (!(levelProp.Value is JArray arr))
                    {
                        throw new SaveCorruptedException(
                            $"levels['{levelProp.Name}'] in '{sourceName}' must be an array.");
                    }

                    for (int i = 0; i < arr.Count; i++)
                    {
                        if (!(arr[i] is JObject entryObj))
                        {
                            throw new SaveCorruptedException(
                                $"levels.{levelProp.Name}[{i}] in '{sourceName}' must be an object.");
                        }

                        string ctx = $"{sourceName}.levels.{levelProp.Name}[{i}]";
                        allEntries.Add(ParseHighScoreEntry(entryObj, ctx, exFactory, defaultLevelId: levelProp.Name));
                    }
                }

                return allEntries;
            }

            if (!string.Equals(schemaVersion, SupportedSchemaVersion, StringComparison.Ordinal))
            {
                throw new SaveCorruptedException(
                    $"Unsupported highscores schemaVersion '{schemaVersion}' in '{sourceName}' (expected '{SupportedSchemaVersion}' or '{HighScoresV2SchemaVersion}').");
            }

            int maxEntries = JsonValidationHelper.OptionalInt(root, "maxEntries", DefaultMaxHighScores, sourceName, exFactory);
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
                entries.Add(ParseHighScoreEntry(entryObj, ctx, exFactory));
            }

            return entries;
        }

        private static HighScoreEntry ParseHighScoreEntry(
            JObject entryObj,
            string ctx,
            Func<string, Exception> exFactory,
            string defaultLevelId = null)
        {
            string levelId = string.IsNullOrWhiteSpace(defaultLevelId)
                ? JsonValidationHelper.RequireString(entryObj, "levelId", ctx, exFactory)
                : JsonValidationHelper.OptionalString(entryObj, "levelId", defaultLevelId, ctx, exFactory);
            if (string.IsNullOrWhiteSpace(levelId))
            {
                throw new SaveCorruptedException($"Property 'levelId' in {ctx} cannot be empty.");
            }

            return new HighScoreEntry(
                JsonValidationHelper.RequireString(entryObj, "playerName", ctx, exFactory),
                levelId,
                JsonValidationHelper.RequireInt(entryObj, "score", ctx, exFactory),
                JsonValidationHelper.RequireInt(entryObj, "turnsUsed", ctx, exFactory),
                JsonValidationHelper.RequireInt(entryObj, "survivingUnits", ctx, exFactory),
                JsonValidationHelper.RequireUtcDateTime(entryObj, "achievedAt", ctx, exFactory),
                ParseOptionalDifficulty(entryObj, ctx, exFactory));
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
