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
                minFinalDamage: 1,
                remainingMpAttackBonusPerPoint: 0.08f);

            var scoring = new ScoringBalance(
                killBonus: 50,
                survivingUnitBonus: 150,
                parTurnSavedBonus: 100,
                flankHitBonus: 30);

            var terrains = new Dictionary<TerrainType, TerrainConfig>
            {
                [TerrainType.Plain] = new TerrainConfig(TerrainType.Plain, 1, 0, 1.00f, 0, true),
                [TerrainType.Forest] = new TerrainConfig(TerrainType.Forest, 2, 3, 1.00f, 0, true),
                [TerrainType.Hill] = new TerrainConfig(TerrainType.Hill, 2, 2, 1.10f, 1, true),
                [TerrainType.Obstacle] = new TerrainConfig(TerrainType.Obstacle, 999, 0, 1.00f, 0, false)
            };

            var skills = new Dictionary<string, SkillConfig>(StringComparer.Ordinal)
            {
                ["HealSkill"] = new SkillConfig(
                    "HealSkill", SkillType.Heal, minRange: 0, maxRange: 1, cooldownTurns: 0,
                    maxUsesPerBattle: 1, healAmount: 25),
                ["WhirlwindSkill"] = new SkillConfig(
                    "WhirlwindSkill", SkillType.Whirlwind, minRange: 0, maxRange: 0, cooldownTurns: 4,
                    maxUsesPerBattle: 0, damageMultiplier: 0.85f, triggersCounter: false, healPerTargetHit: 2),
                ["PiercingThrustSkill"] = new SkillConfig(
                    "PiercingThrustSkill", SkillType.PiercingThrust, minRange: 1, maxRange: 2, cooldownTurns: 4,
                    maxUsesPerBattle: 0, damageMultiplier: 0.90f, lineLength: 2, triggersCounter: false,
                    durationRounds: 1, movePointsPenalty: 1),
                ["BladeFocusSkill"] = new SkillConfig(
                    "BladeFocusSkill", SkillType.AttackBuff, minRange: 0, maxRange: 0, cooldownTurns: 3,
                    maxUsesPerBattle: 0, attackBonusMultiplier: 0.35f, durationRounds: 1),
                ["GuardSkill"] = new SkillConfig(
                    "GuardSkill", SkillType.Guard, minRange: 0, maxRange: 0, cooldownTurns: 5,
                    maxUsesPerBattle: 0, aoeRadius: 1, damageReduction: 1.00f, durationRounds: 0, blockHits: 1),
                ["RetreatShotSkill"] = new SkillConfig(
                    "RetreatShotSkill", SkillType.RetreatShot, minRange: 1, maxRange: 2, cooldownTurns: 4,
                    maxUsesPerBattle: 0, damageMultiplier: 0.96f, retreatDistance: 2, triggersCounter: false),
                ["SiegeQuakeSkill"] = new SkillConfig(
                    "SiegeQuakeSkill", SkillType.SiegeQuake, minRange: 0, maxRange: 0, cooldownTurns: 3,
                    maxUsesPerBattle: 0, damageMultiplier: 0.95f, triggersCounter: false,
                    defenseBonus: 4, damageReduction: 0.35f, durationRounds: 1),
                ["StoneBarrageSkill"] = new SkillConfig(
                    "StoneBarrageSkill", SkillType.StoneBarrage, minRange: 1, maxRange: 6, cooldownTurns: 5,
                    maxUsesPerBattle: 0, baseDamage: 26, aoeRadius: 1, triggersCounter: false),
                ["FireArrowVolleySkill"] = new SkillConfig(
                    "FireArrowVolleySkill", SkillType.FireArrowVolley, minRange: 1, maxRange: 7, cooldownTurns: 4,
                    maxUsesPerBattle: 0, baseDamage: 21, aoeRadius: 1, triggersCounter: false)
            };

            var units = new Dictionary<UnitClass, UnitClassConfig>
            {
                [UnitClass.Sword] = new UnitClassConfig(
                    UnitClass.Sword, WeaponType.Sword, 105, 23, 8, 3, 1, 1, true, new[] { "HealSkill", "BladeFocusSkill" }),
                [UnitClass.Axe] = new UnitClassConfig(
                    UnitClass.Axe, WeaponType.Axe, 115, 28, 6, 2, 1, 1, true, new[] { "HealSkill", "WhirlwindSkill" }),
                [UnitClass.Lance] = new UnitClassConfig(
                    UnitClass.Lance, WeaponType.Lance, 110, 24, 9, 3, 1, 1, true, new[] { "HealSkill", "PiercingThrustSkill" }),
                [UnitClass.Archer] = new UnitClassConfig(
                    UnitClass.Archer, WeaponType.Bow, 80, 22, 4, 3, 2, 2, false, new[] { "HealSkill", "RetreatShotSkill" }),
                [UnitClass.Shield] = new UnitClassConfig(
                    UnitClass.Shield, WeaponType.Shield, 135, 17, 14, 2, 1, 1, true, new[] { "HealSkill", "GuardSkill" }),
                [UnitClass.Boss] = new UnitClassConfig(
                    UnitClass.Boss, WeaponType.BossHeavy, 280, 33, 12, 2, 1, 1, true, new[] { "HealSkill", "SiegeQuakeSkill" }, 0.50f)
            };

            var playerTacticalSkills = new[] { "StoneBarrageSkill", "FireArrowVolleySkill" };
            return new BalanceConfig("1.0", combat, scoring, terrains, skills, units, playerTacticalSkills);
        }

        public static LevelDefinition CreateCustomLevel(
            int width = 11,
            int height = 8,
            ObjectiveType objectiveType = ObjectiveType.Elimination,
            int targetTurns = 0,
            int parTurns = 8,
            int maxTurnLimit = 14,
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
            int width = 11,
            int height = 8,
            ObjectiveType objectiveType = ObjectiveType.Elimination,
            int targetTurns = 0,
            int parTurns = 10,
            int maxTurnLimit = 18,
            int baseClearScore = 500,
            HexCoord? defensePoint = null,
            IReadOnlyList<SpecialTileDefinition> specialTiles = null,
            TurnPhase initialPhase = TurnPhase.PlayerPhase,
            DifficultyLevel difficulty = DifficultyLevel.Normal)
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
            var factory = new UnitFactory(balance, new RuleEngine(balance));
            return new BattleSession(level, balance, factory.CreatePlayerTacticalSkills(), initialPhase, difficulty);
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
