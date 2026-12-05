using System;
using System.Collections.Generic;
using System.IO;
using HexStrategy.Core.Entities;
using HexStrategy.Core.Exceptions;
using HexStrategy.Core.Interfaces;
using Newtonsoft.Json.Linq;

namespace HexStrategy.Data
{
    public sealed class JsonBalanceLoader : IBalanceRepository
    {
        public const string SupportedSchemaVersion = "1.0";

        private readonly string _streamingAssetsRoot;

        public JsonBalanceLoader(string streamingAssetsRoot)
        {
            if (string.IsNullOrWhiteSpace(streamingAssetsRoot))
            {
                throw new InvalidLevelDataException("StreamingAssets root path cannot be null or empty.");
            }

            _streamingAssetsRoot = streamingAssetsRoot;
        }

        public BalanceConfig LoadBalanceConfig()
        {
            string filePath = Path.Combine(_streamingAssetsRoot, "config", "balance.json");
            if (!File.Exists(filePath))
            {
                throw new InvalidLevelDataException($"Balance configuration file not found at '{filePath}'.");
            }

            string json;
            try
            {
                json = File.ReadAllText(filePath);
            }
            catch (IOException ex)
            {
                throw new InvalidLevelDataException($"Failed to read balance configuration file '{filePath}'.", ex);
            }
            catch (UnauthorizedAccessException ex)
            {
                throw new InvalidLevelDataException($"Access denied reading balance configuration file '{filePath}'.", ex);
            }

            return ParseAndValidate(json, filePath);
        }

        public BalanceConfig ParseAndValidate(string json, string sourceName = "balance.json")
        {
            Func<string, Exception> exFactory = msg => new InvalidLevelDataException(msg);

            JObject root = JsonValidationHelper.ParseRootObject(json, sourceName, exFactory);
            string schemaVersion = JsonValidationHelper.RequireString(root, "schemaVersion", sourceName, exFactory);
            if (!string.Equals(schemaVersion, SupportedSchemaVersion, StringComparison.Ordinal))
            {
                throw new InvalidLevelDataException(
                    $"Unsupported balance schemaVersion '{schemaVersion}' in '{sourceName}' (expected '{SupportedSchemaVersion}').");
            }

            CombatBalance combat = ParseCombat(root, exFactory);
            ScoringBalance scoring = ParseScoring(root, exFactory);
            Dictionary<TerrainType, TerrainConfig> terrains = ParseTerrains(root, exFactory);
            Dictionary<string, SkillConfig> skills = ParseSkills(root, exFactory);
            Dictionary<UnitClass, UnitClassConfig> units = ParseUnits(root, exFactory);
            List<string> playerTacticalSkills = ParsePlayerTacticalSkills(root, exFactory);
            Dictionary<DifficultyLevel, DifficultyConfig> difficulties = ParseDifficulties(root, exFactory);
            DefenseObjectiveDefaultsConfig defenseObjective = ParseDefenseObjectiveDefaults(root, exFactory);

            return new BalanceConfig(
                schemaVersion,
                combat,
                scoring,
                terrains,
                skills,
                units,
                playerTacticalSkills,
                difficulties,
                defenseObjective);
        }

        private static Dictionary<DifficultyLevel, DifficultyConfig> ParseDifficulties(
            JObject root,
            Func<string, Exception> exFactory)
        {
            if (!root.TryGetValue("difficulties", out JToken token) || token.Type == JTokenType.Null)
            {
                return null;
            }

            if (!(token is JObject diffRoot))
            {
                throw new InvalidLevelDataException("Property 'difficulties' in balance.json must be an object.");
            }

            var result = new Dictionary<DifficultyLevel, DifficultyConfig>();
            foreach (JProperty prop in diffRoot.Properties())
            {
                DifficultyLevel difficulty = JsonValidationHelper.ParseStrictEnum<DifficultyLevel>(
                    prop.Name,
                    "balance.difficulties",
                    exFactory);
                if (!(prop.Value is JObject obj))
                {
                    throw new InvalidLevelDataException($"Difficulty entry '{prop.Name}' in balance.json must be an object.");
                }

                string ctx = $"balance.difficulties.{prop.Name}";
                result[difficulty] = new DifficultyConfig(
                    difficulty,
                    JsonValidationHelper.RequireString(obj, "displayName", ctx, exFactory),
                    JsonValidationHelper.RequireFloat(obj, "enemyStatMultiplier", ctx, exFactory),
                    JsonValidationHelper.RequireFloat(obj, "aiTacticalFocusMultiplier", ctx, exFactory),
                    JsonValidationHelper.RequireFloat(obj, "aiSkillUsageBonus", ctx, exFactory),
                    JsonValidationHelper.RequireFloat(obj, "scoreMultiplier", ctx, exFactory));
            }

            return result;
        }

        private static DefenseObjectiveDefaultsConfig ParseDefenseObjectiveDefaults(
            JObject root,
            Func<string, Exception> exFactory)
        {
            if (!root.TryGetValue("defenseObjective", out JToken token) || token.Type == JTokenType.Null)
            {
                return null;
            }

            if (!(token is JObject obj))
            {
                throw new InvalidLevelDataException("Property 'defenseObjective' in balance.json must be an object.");
            }

            const string ctx = "balance.defenseObjective";
            return new DefenseObjectiveDefaultsConfig(
                JsonValidationHelper.RequireString(obj, "defaultName", ctx, exFactory),
                JsonValidationHelper.RequireInt(obj, "defaultMaxHp", ctx, exFactory),
                JsonValidationHelper.RequireInt(obj, "defaultDef", ctx, exFactory));
        }

        private static CombatBalance ParseCombat(JObject root, Func<string, Exception> exFactory)
        {
            JObject obj = JsonValidationHelper.RequireObject(root, "combat", "balance.json", exFactory);
            return new CombatBalance(
                JsonValidationHelper.RequireFloat(obj, "triangleAdvantageMultiplier", "balance.combat", exFactory),
                JsonValidationHelper.RequireFloat(obj, "triangleDisadvantageMultiplier", "balance.combat", exFactory),
                JsonValidationHelper.RequireFloat(obj, "flankingMultiplier", "balance.combat", exFactory),
                JsonValidationHelper.RequireFloat(obj, "counterAttackMultiplier", "balance.combat", exFactory),
                JsonValidationHelper.RequireInt(obj, "minFinalDamage", "balance.combat", exFactory),
                JsonValidationHelper.RequireFloat(obj, "remainingMpAttackBonusPerPoint", "balance.combat", exFactory));
        }

        private static ScoringBalance ParseScoring(JObject root, Func<string, Exception> exFactory)
        {
            JObject obj = JsonValidationHelper.RequireObject(root, "scoring", "balance.json", exFactory);
            return new ScoringBalance(
                JsonValidationHelper.RequireInt(obj, "killBonus", "balance.scoring", exFactory),
                JsonValidationHelper.RequireInt(obj, "survivingUnitBonus", "balance.scoring", exFactory),
                JsonValidationHelper.RequireInt(obj, "parTurnSavedBonus", "balance.scoring", exFactory),
                JsonValidationHelper.RequireInt(obj, "flankHitBonus", "balance.scoring", exFactory));
        }

        private static Dictionary<TerrainType, TerrainConfig> ParseTerrains(
            JObject root,
            Func<string, Exception> exFactory)
        {
            JObject terrainsObj = JsonValidationHelper.RequireObject(root, "terrains", "balance.json", exFactory);
            var terrains = new Dictionary<TerrainType, TerrainConfig>();

            foreach (JProperty prop in terrainsObj.Properties())
            {
                TerrainType terrainType = JsonValidationHelper.ParseStrictEnum<TerrainType>(
                    prop.Name,
                    "balance.terrains",
                    exFactory);
                if (!(prop.Value is JObject tileObj))
                {
                    throw new InvalidLevelDataException($"Terrain entry '{prop.Name}' must be a JSON object.");
                }

                string ctx = $"balance.terrains.{prop.Name}";
                var config = new TerrainConfig(
                    terrainType,
                    JsonValidationHelper.RequireInt(tileObj, "moveCost", ctx, exFactory),
                    JsonValidationHelper.RequireInt(tileObj, "defenseBonus", ctx, exFactory),
                    JsonValidationHelper.RequireFloat(tileObj, "attackMultiplier", ctx, exFactory),
                    JsonValidationHelper.RequireInt(tileObj, "archerRangeBonus", ctx, exFactory),
                    JsonValidationHelper.RequireBool(tileObj, "isPassable", ctx, exFactory));

                terrains[terrainType] = config;
            }

            return terrains;
        }

        private static Dictionary<string, SkillConfig> ParseSkills(
            JObject root,
            Func<string, Exception> exFactory)
        {
            JObject skillsObj = JsonValidationHelper.RequireObject(root, "skills", "balance.json", exFactory);
            var skills = new Dictionary<string, SkillConfig>(StringComparer.Ordinal);

            foreach (JProperty prop in skillsObj.Properties())
            {
                string skillId = prop.Name;
                if (string.IsNullOrWhiteSpace(skillId) || !(prop.Value is JObject skillObj))
                {
                    throw new InvalidLevelDataException($"Skill entry '{skillId}' must be a valid JSON object.");
                }

                string ctx = $"balance.skills.{skillId}";
                SkillType skillType = JsonValidationHelper.RequireEnum<SkillType>(skillObj, "skillType", ctx, exFactory);
                int minRange = JsonValidationHelper.RequireInt(skillObj, "minRange", ctx, exFactory);
                int maxRange = JsonValidationHelper.RequireInt(skillObj, "maxRange", ctx, exFactory);
                int cooldownTurns = skillObj.ContainsKey("cooldownTurns")
                    ? JsonValidationHelper.RequireInt(skillObj, "cooldownTurns", ctx, exFactory)
                    : JsonValidationHelper.RequireInt(skillObj, "cooldown", ctx, exFactory);
                int maxUsesPerBattle = JsonValidationHelper.OptionalInt(skillObj, "maxUsesPerBattle", 0, ctx, exFactory);

                SkillConfig cfg;
                switch (skillType)
                {
                    case SkillType.Heal:
                        cfg = new SkillConfig(
                            skillId,
                            skillType,
                            minRange,
                            maxRange,
                            cooldownTurns,
                            maxUsesPerBattle: maxUsesPerBattle,
                            healAmount: JsonValidationHelper.RequireInt(skillObj, "healAmount", ctx, exFactory));
                        break;

                    case SkillType.Whirlwind:
                        cfg = new SkillConfig(
                            skillId,
                            skillType,
                            minRange,
                            maxRange,
                            cooldownTurns,
                            maxUsesPerBattle: maxUsesPerBattle,
                            damageMultiplier: JsonValidationHelper.RequireFloat(skillObj, "damageMultiplier", ctx, exFactory),
                            triggersCounter: JsonValidationHelper.RequireBool(skillObj, "triggersCounter", ctx, exFactory),
                            healPerTargetHit: JsonValidationHelper.OptionalInt(skillObj, "healPerTargetHit", 0, ctx, exFactory));
                        break;

                    case SkillType.PiercingThrust:
                        cfg = new SkillConfig(
                            skillId,
                            skillType,
                            minRange,
                            maxRange,
                            cooldownTurns,
                            maxUsesPerBattle: maxUsesPerBattle,
                            damageMultiplier: JsonValidationHelper.RequireFloat(skillObj, "damageMultiplier", ctx, exFactory),
                            lineLength: JsonValidationHelper.RequireInt(skillObj, "lineLength", ctx, exFactory),
                            triggersCounter: JsonValidationHelper.RequireBool(skillObj, "triggersCounter", ctx, exFactory),
                            durationRounds: JsonValidationHelper.OptionalInt(skillObj, "durationRounds", 1, ctx, exFactory),
                            movePointsPenalty: JsonValidationHelper.OptionalInt(skillObj, "movePointsPenalty", 0, ctx, exFactory));
                        break;

                    case SkillType.AttackBuff:
                        cfg = new SkillConfig(
                            skillId,
                            skillType,
                            minRange,
                            maxRange,
                            cooldownTurns,
                            maxUsesPerBattle: maxUsesPerBattle,
                            attackBonusMultiplier: JsonValidationHelper.RequireFloat(skillObj, "attackBonusMultiplier", ctx, exFactory),
                            durationRounds: JsonValidationHelper.RequireInt(skillObj, "durationRounds", ctx, exFactory));
                        break;

                    case SkillType.Guard:
                        cfg = new SkillConfig(
                            skillId,
                            skillType,
                            minRange,
                            maxRange,
                            cooldownTurns,
                            maxUsesPerBattle: maxUsesPerBattle,
                            aoeRadius: JsonValidationHelper.OptionalInt(skillObj, "aoeRadius", 1, ctx, exFactory),
                            damageReduction: JsonValidationHelper.RequireFloat(skillObj, "damageReduction", ctx, exFactory),
                            durationRounds: JsonValidationHelper.OptionalInt(skillObj, "durationRounds", 0, ctx, exFactory),
                            blockHits: JsonValidationHelper.OptionalInt(skillObj, "blockHits", 1, ctx, exFactory));
                        break;

                    case SkillType.RetreatShot:
                        cfg = new SkillConfig(
                            skillId,
                            skillType,
                            minRange,
                            maxRange,
                            cooldownTurns,
                            maxUsesPerBattle: maxUsesPerBattle,
                            damageMultiplier: JsonValidationHelper.RequireFloat(skillObj, "damageMultiplier", ctx, exFactory),
                            retreatDistance: JsonValidationHelper.RequireInt(skillObj, "retreatDistance", ctx, exFactory),
                            triggersCounter: JsonValidationHelper.RequireBool(skillObj, "triggersCounter", ctx, exFactory));
                        break;

                    case SkillType.SiegeQuake:
                        cfg = new SkillConfig(
                            skillId,
                            skillType,
                            minRange,
                            maxRange,
                            cooldownTurns,
                            maxUsesPerBattle: maxUsesPerBattle,
                            damageMultiplier: JsonValidationHelper.RequireFloat(skillObj, "damageMultiplier", ctx, exFactory),
                            triggersCounter: JsonValidationHelper.RequireBool(skillObj, "triggersCounter", ctx, exFactory),
                            defenseBonus: JsonValidationHelper.OptionalInt(skillObj, "defenseBonus", 0, ctx, exFactory),
                            damageReduction: JsonValidationHelper.RequireFloat(skillObj, "damageReduction", ctx, exFactory),
                            durationRounds: JsonValidationHelper.RequireInt(skillObj, "durationRounds", ctx, exFactory));
                        break;

                    case SkillType.StoneBarrage:
                    case SkillType.FireArrowVolley:
                        cfg = new SkillConfig(
                            skillId,
                            skillType,
                            minRange,
                            maxRange,
                            cooldownTurns,
                            maxUsesPerBattle: maxUsesPerBattle,
                            baseDamage: JsonValidationHelper.RequireInt(skillObj, "baseDamage", ctx, exFactory),
                            aoeRadius: JsonValidationHelper.OptionalInt(skillObj, "aoeRadius", 1, ctx, exFactory),
                            triggersCounter: JsonValidationHelper.OptionalBool(skillObj, "triggersCounter", false, ctx, exFactory));
                        break;

                    default:
                        throw new InvalidLevelDataException($"Unsupported SkillType '{skillType}' in {ctx}.");
                }

                skills[skillId] = cfg;
            }

            string[] requiredSkills =
            {
                "HealSkill",
                "WhirlwindSkill",
                "PiercingThrustSkill",
                "BladeFocusSkill",
                "GuardSkill",
                "RetreatShotSkill",
                "SiegeQuakeSkill",
                "StoneBarrageSkill",
                "FireArrowVolleySkill"
            };
            for (int i = 0; i < requiredSkills.Length; i++)
            {
                if (!skills.ContainsKey(requiredSkills[i]))
                {
                    throw new InvalidLevelDataException(
                        $"Balance configuration is missing required skill '{requiredSkills[i]}'.");
                }
            }

            return skills;
        }

        private static List<string> ParsePlayerTacticalSkills(
            JObject root,
            Func<string, Exception> exFactory)
        {
            JArray arr = JsonValidationHelper.RequireArray(root, "playerTacticalSkills", "balance.json", exFactory);
            var ids = new List<string>(arr.Count);
            for (int i = 0; i < arr.Count; i++)
            {
                if (arr[i].Type != JTokenType.String || string.IsNullOrWhiteSpace(arr[i].Value<string>()))
                {
                    throw new InvalidLevelDataException(
                        $"playerTacticalSkills[{i}] in balance.json must be a non-empty string.");
                }

                ids.Add(arr[i].Value<string>());
            }

            return ids;
        }

        private static Dictionary<UnitClass, UnitClassConfig> ParseUnits(
            JObject root,
            Func<string, Exception> exFactory)
        {
            JObject unitsObj = JsonValidationHelper.RequireObject(root, "units", "balance.json", exFactory);
            var units = new Dictionary<UnitClass, UnitClassConfig>();

            foreach (JProperty prop in unitsObj.Properties())
            {
                // Explicitly rejects unknown classes (including Berserker) via strict enum parse
                UnitClass unitClass = JsonValidationHelper.ParseStrictEnum<UnitClass>(
                    prop.Name,
                    "balance.units",
                    exFactory);
                if (!(prop.Value is JObject unitObj))
                {
                    throw new InvalidLevelDataException($"Unit entry '{prop.Name}' must be a JSON object.");
                }

                string ctx = $"balance.units.{prop.Name}";
                WeaponType weaponType = JsonValidationHelper.RequireEnum<WeaponType>(unitObj, "weaponType", ctx, exFactory);
                int maxHp = JsonValidationHelper.RequireInt(unitObj, "maxHp", ctx, exFactory);
                int atk = JsonValidationHelper.RequireInt(unitObj, "atk", ctx, exFactory);
                int def = JsonValidationHelper.RequireInt(unitObj, "def", ctx, exFactory);
                int movePoints = JsonValidationHelper.RequireInt(unitObj, "movePoints", ctx, exFactory);
                int minRange = JsonValidationHelper.RequireInt(unitObj, "minRange", ctx, exFactory);
                int maxRange = JsonValidationHelper.RequireInt(unitObj, "maxRange", ctx, exFactory);
                bool canMeleeCounter = JsonValidationHelper.RequireBool(unitObj, "canMeleeCounter", ctx, exFactory);

                JArray skillArray = JsonValidationHelper.RequireArray(unitObj, "skills", ctx, exFactory);
                var skillIds = new List<string>(skillArray.Count);
                for (int i = 0; i < skillArray.Count; i++)
                {
                    if (skillArray[i].Type != JTokenType.String || string.IsNullOrWhiteSpace(skillArray[i].Value<string>()))
                    {
                        throw new InvalidLevelDataException($"Skill id at index {i} in {ctx}.skills must be a non-empty string.");
                    }

                    skillIds.Add(skillArray[i].Value<string>());
                }

                float enrageThreshold = 0.50f;
                if (unitClass == UnitClass.Boss)
                {
                    enrageThreshold = JsonValidationHelper.RequireFloat(unitObj, "enrageHpThreshold", ctx, exFactory);
                }

                units[unitClass] = new UnitClassConfig(
                    unitClass,
                    weaponType,
                    maxHp,
                    atk,
                    def,
                    movePoints,
                    minRange,
                    maxRange,
                    canMeleeCounter,
                    skillIds,
                    enrageThreshold);
            }

            return units;
        }
    }
}
