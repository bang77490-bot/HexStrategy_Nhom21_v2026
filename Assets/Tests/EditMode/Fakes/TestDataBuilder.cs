using System;
using System.Collections.Generic;
using HexStrategy.Core.AI;
using HexStrategy.Core.Entities;
using HexStrategy.Core.Interfaces;
using HexStrategy.Core.Patterns;
using HexStrategy.Core.Rules;

namespace HexStrategy.Tests.EditMode.Fakes
{
    /// <summary>
    /// Deterministic test fixture builder providing standard BalanceConfig (matching balance.json)
    /// and clean isolated BattleSession/TurnManager instances without disk I/O.
    /// </summary>
    public static class TestDataBuilder
    {
        public static BalanceConfig CreateStandardBalance()
        {
            var combat = new CombatBalance(
                triangleAdvantageMultiplier: 1.25f,
                triangleDisadvantageMultiplier: 0.80f,
                flankingMultiplier: 1.20f,
                counterAttackMultiplier: 0.75f,
                minFinalDamage: 1);

            var scoring = new ScoringBalance(
                killBonus: 50,
                survivingUnitBonus: 150,
                parTurnSavedBonus: 100,
                flankHitBonus: 30,
                collisionHitBonus: 40);

            var terrains = new Dictionary<TerrainType, TerrainConfig>
            {
                [TerrainType.Plain] = new TerrainConfig(TerrainType.Plain, 1, 0, 1.00f, 0, true, false),
                [TerrainType.Forest] = new TerrainConfig(TerrainType.Forest, 2, 3, 1.00f, 0, true, false),
                [TerrainType.Hill] = new TerrainConfig(TerrainType.Hill, 2, 2, 1.10f, 1, true, false),
                [TerrainType.Obstacle] = new TerrainConfig(TerrainType.Obstacle, 999, 0, 1.00f, 0, false, true)
            };

            var skills = new Dictionary<string, SkillConfig>(StringComparer.Ordinal)
            {
                ["PushSkill"] = new SkillConfig(
                    "PushSkill", SkillType.Push, minRange: 1, maxRange: 1, cooldown: 2,
                    damageMultiplier: 0.85f, pushDistance: 1, collisionDamage: 8, triggersCounter: false),
                ["GuardSkill"] = new SkillConfig(
                    "GuardSkill", SkillType.Guard, minRange: 0, maxRange: 0, cooldown: 2,
                    damageReduction: 0.40f, durationRounds: 1),
                ["HealSkill"] = new SkillConfig(
                    "HealSkill", SkillType.Heal, minRange: 0, maxRange: 1, cooldown: 3,
                    healAmount: 25)
            };

            var units = new Dictionary<UnitClass, UnitClassConfig>
            {
                [UnitClass.Sword] = new UnitClassConfig(
                    UnitClass.Sword, WeaponType.Sword, 100, 26, 8, 3, 1, 1, true, new[] { "HealSkill" }),
                [UnitClass.Axe] = new UnitClassConfig(
                    UnitClass.Axe, WeaponType.Axe, 110, 30, 6, 3, 1, 1, true, new[] { "PushSkill" }),
                [UnitClass.Lance] = new UnitClassConfig(
                    UnitClass.Lance, WeaponType.Lance, 105, 27, 9, 3, 1, 1, true, new[] { "PushSkill" }),
                [UnitClass.Archer] = new UnitClassConfig(
                    UnitClass.Archer, WeaponType.Bow, 75, 25, 4, 3, 2, 2, false, new[] { "HealSkill" }),
                [UnitClass.Shield] = new UnitClassConfig(
                    UnitClass.Shield, WeaponType.Shield, 140, 18, 14, 2, 1, 1, true, new[] { "GuardSkill" }),
                [UnitClass.Boss] = new UnitClassConfig(
                    UnitClass.Boss, WeaponType.BossHeavy, 260, 34, 11, 2, 1, 1, true, new[] { "PushSkill", "GuardSkill" }, 0.50f)
            };

            return new BalanceConfig("1.0", combat, scoring, terrains, skills, units);
        }

        public static LevelDefinition CreateCustomLevel(
            int width = 7,
            int height = 5,
            ObjectiveType objectiveType = ObjectiveType.Elimination,
            int targetTurns = 0,
            int parTurns = 6,
            int maxTurnLimit = 10,
            int baseClearScore = 500,
            HexCoord? defensePoint = null,
            IReadOnlyList<SpecialTileDefinition> specialTiles = null,
            IReadOnlyList<EnemySpawnDefinition> enemies = null,
            string levelId = "test_level")
        {
            var spawns = new[]
            {
                HexCoord.FromOddR(0, 0),
                HexCoord.FromOddR(0, 1),
                HexCoord.FromOddR(0, 2)
            };

            IReadOnlyList<SpecialTileDefinition> specials = specialTiles ?? Array.Empty<SpecialTileDefinition>();
            IReadOnlyList<EnemySpawnDefinition> enemyList = enemies ?? new[]
            {
                new EnemySpawnDefinition(
                    "E_PLACEHOLDER",
                    objectiveType == ObjectiveType.BossKill ? UnitClass.Boss : UnitClass.Sword,
                    objectiveType == ObjectiveType.BossKill ? AIType.Boss : AIType.Aggressive,
                    HexCoord.FromOddR(width - 1, height - 1),
                    1.0f)
            };

            return new LevelDefinition(
                "1.0",
                levelId,
                1,
                "Test Arena",
                width,
                height,
                spawns.Length,
                objectiveType,
                targetTurns,
                parTurns,
                maxTurnLimit,
                baseClearScore,
                defensePoint,
                spawns,
                specials,
                enemyList);
        }

        public static BattleSession CreateEmptySession(
            BalanceConfig balance,
            int width = 7,
            int height = 5,
            ObjectiveType objectiveType = ObjectiveType.Elimination,
            int targetTurns = 0,
            int parTurns = 6,
            int maxTurnLimit = 10,
            int baseClearScore = 500,
            HexCoord? defensePoint = null,
            IReadOnlyList<SpecialTileDefinition> specialTiles = null)
        {
            LevelDefinition level = CreateCustomLevel(
                width,
                height,
                objectiveType,
                targetTurns,
                parTurns,
                maxTurnLimit,
                baseClearScore,
                defensePoint,
                specialTiles);
            return new BattleSession(level, balance);
        }

        public static TurnManager CreateTurnManager(
            BattleSession session,
            BalanceConfig balance,
            RuleEngine ruleEngine = null,
            IPathfinder pathfinder = null,
            IReadOnlyDictionary<AIType, IAIStrategy> aiOverride = null)
        {
            RuleEngine engine = ruleEngine ?? new RuleEngine(balance);
            IPathfinder pf = pathfinder ?? new Pathfinder();
            var validator = new MoveValidator(pf);
            var victoryEvaluator = new VictoryEvaluator();
            var scoreCalculator = new ScoreCalculator(balance);

            IReadOnlyDictionary<AIType, IAIStrategy> strategies = aiOverride ?? new Dictionary<AIType, IAIStrategy>
            {
                [AIType.Aggressive] = new AggressiveAI(engine, pf),
                [AIType.TriangleHunter] = new TriangleHunterAI(engine, pf),
                [AIType.Boss] = new BossAI(engine, pf)
            };

            return new TurnManager(session, validator, engine, pf, victoryEvaluator, scoreCalculator, strategies);
        }
    }
}
