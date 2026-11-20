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

            return new BalanceConfig(schemaVersion, combat, scoring, terrains, skills, units);
        }

        private static CombatBalance ParseCombat(JObject root, Func<string, Exception> exFactory)
        {
            JObject obj = JsonValidationHelper.RequireObject(root, "combat", "balance.json", exFactory);
            return new CombatBalance(
                JsonValidationHelper.RequireFloat(obj, "triangleAdvantageMultiplier", "balance.combat", exFactory),
                JsonValidationHelper.RequireFloat(obj, "triangleDisadvantageMultiplier", "balance.combat", exFactory),
                JsonValidationHelper.RequireFloat(obj, "flankingMultiplier", "balance.combat", exFactory),
                JsonValidationHelper.RequireFloat(obj, "counterAttackMultiplier", "balance.combat", exFactory),
                JsonValidationHelper.RequireInt(obj, "minFinalDamage", "balance.combat", exFactory));
        }

        private static ScoringBalance ParseScoring(JObject root, Func<string, Exception> exFactory)
        {
            JObject obj = JsonValidationHelper.RequireObject(root, "scoring", "balance.json", exFactory);
            return new ScoringBalance(
                JsonValidationHelper.RequireInt(obj, "killBonus", "balance.scoring", exFactory),
                JsonValidationHelper.RequireInt(obj, "survivingUnitBonus", "balance.scoring", exFactory),
                JsonValidationHelper.RequireInt(obj, "parTurnSavedBonus", "balance.scoring", exFactory),
                JsonValidationHelper.RequireInt(obj, "flankHitBonus", "balance.scoring", exFactory),
                JsonValidationHelper.RequireInt(obj, "collisionHitBonus", "balance.scoring", exFactory));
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
                    JsonValidationHelper.RequireBool(tileObj, "isPassable", ctx, exFactory),
                    JsonValidationHelper.RequireBool(tileObj, "triggersCollision", ctx, exFactory));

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
                int cooldown = JsonValidationHelper.RequireInt(skillObj, "cooldown", ctx, exFactory);

                SkillConfig cfg;
                switch (skillType)
                {
                    case SkillType.Push:
                        cfg = new SkillConfig(
                            skillId,
                            skillType,
                            minRange,
                            maxRange,
                            cooldown,
                            damageMultiplier: JsonValidationHelper.RequireFloat(skillObj, "damageMultiplier", ctx, exFactory),
                            pushDistance: JsonValidationHelper.RequireInt(skillObj, "pushDistance", ctx, exFactory),
                            collisionDamage: JsonValidationHelper.RequireInt(skillObj, "collisionDamage", ctx, exFactory),
                            triggersCounter: JsonValidationHelper.RequireBool(skillObj, "triggersCounter", ctx, exFactory));
                        break;

                    case SkillType.Guard:
                        cfg = new SkillConfig(
                            skillId,
                            skillType,
                            minRange,
                            maxRange,
                            cooldown,
                            damageReduction: JsonValidationHelper.RequireFloat(skillObj, "damageReduction", ctx, exFactory),
                            durationRounds: JsonValidationHelper.RequireInt(skillObj, "durationRounds", ctx, exFactory));
                        break;

                    case SkillType.Heal:
                        cfg = new SkillConfig(
                            skillId,
                            skillType,
                            minRange,
                            maxRange,
                            cooldown,
                            healAmount: JsonValidationHelper.RequireInt(skillObj, "healAmount", ctx, exFactory));
                        break;

                    default:
                        throw new InvalidLevelDataException($"Unsupported SkillType '{skillType}' in {ctx}.");
                }

                skills[skillId] = cfg;
            }

            if (!skills.ContainsKey("PushSkill") || !skills.ContainsKey("GuardSkill") || !skills.ContainsKey("HealSkill"))
            {
                throw new InvalidLevelDataException(
                    "Balance configuration must define PushSkill, GuardSkill, and HealSkill.");
            }

            return skills;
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
