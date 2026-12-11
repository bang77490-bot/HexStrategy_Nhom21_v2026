using System;
using System.Collections.Generic;
using System.IO;
using HexStrategy.App.View;
using HexStrategy.Core.AI;
using HexStrategy.Core.Entities;
using HexStrategy.Core.Exceptions;
using HexStrategy.Core.Interfaces;
using HexStrategy.Core.Patterns;
using HexStrategy.Core.Rules;
using HexStrategy.Data;
using HexStrategy.Tests.EditMode.Fakes;
using NUnit.Framework;
using UnityEngine;

namespace HexStrategy.Tests.EditMode.UnitTests
{
    [TestFixture]
    public sealed class DifficultyAndDefenseObjectiveTests
    {
        private BalanceConfig _balance;
        private RuleEngine _ruleEngine;
        private Pathfinder _pathfinder;
        private MoveValidator _moveValidator;
        private UnitFactory _factory;

        [SetUp]
        public void SetUp()
        {
            string streamingRoot = Path.Combine(Application.dataPath, "StreamingAssets");
            _balance = new JsonBalanceLoader(streamingRoot).LoadBalanceConfig();
            _ruleEngine = new RuleEngine(_balance);
            _pathfinder = new Pathfinder();
            _moveValidator = new MoveValidator(_pathfinder);
            _factory = new UnitFactory(_balance, _ruleEngine);
        }

        [Test]
        public void DifficultyConfig_AndUnitScaling_MatchHandCalculatedMultipliersFromBalanceJson()
        {
            // Arrange — Sword base stats in balance.json: 105 HP, 23 ATK, 8 DEF
            DifficultyConfig easy = _balance.GetDifficultyConfig(DifficultyLevel.Easy);
            DifficultyConfig normal = _balance.GetDifficultyConfig(DifficultyLevel.Normal);
            DifficultyConfig hard = _balance.GetDifficultyConfig(DifficultyLevel.Hard);

            // Hand-calculated AwayFromZero scaling:
            // Easy (0.85): round(105*0.85=89.25)=89 HP, round(23*0.85=19.55)=20 ATK, round(8*0.85=6.8)=7 DEF
            // Hard (1.15): round(105*1.15=120.75)=121 HP, round(23*1.15=26.45)=26 ATK, round(8*1.15=9.2)=9 DEF

            // Act
            Unit easySword = _factory.CreateUnit("E_EASY", Faction.Enemy, UnitClass.Sword, new HexCoord(0, 0), AIType.Aggressive, easy.EnemyStatMultiplier);
            Unit normalSword = _factory.CreateUnit("E_NORM", Faction.Enemy, UnitClass.Sword, new HexCoord(1, 0), AIType.Aggressive, normal.EnemyStatMultiplier);
            Unit hardSword = _factory.CreateUnit("E_HARD", Faction.Enemy, UnitClass.Sword, new HexCoord(2, 0), AIType.Aggressive, hard.EnemyStatMultiplier);

            // Assert
            Assert.AreEqual(0.85f, easy.EnemyStatMultiplier, 0.001f);
            Assert.AreEqual(0.45f, easy.AiTacticalFocusMultiplier, 0.001f);
            Assert.AreEqual(-40.0f, easy.AiSkillUsageBonus, 0.001f);
            Assert.AreEqual(0.80f, easy.ScoreMultiplier, 0.001f);

            Assert.AreEqual(1.00f, normal.EnemyStatMultiplier, 0.001f);
            Assert.AreEqual(1.00f, normal.AiTacticalFocusMultiplier, 0.001f);
            Assert.AreEqual(0.0f, normal.AiSkillUsageBonus, 0.001f);
            Assert.AreEqual(1.00f, normal.ScoreMultiplier, 0.001f);

            Assert.AreEqual(1.15f, hard.EnemyStatMultiplier, 0.001f);
            Assert.AreEqual(1.30f, hard.AiTacticalFocusMultiplier, 0.001f);
            Assert.AreEqual(25.0f, hard.AiSkillUsageBonus, 0.001f);
            Assert.AreEqual(1.50f, hard.ScoreMultiplier, 0.001f);

            Assert.AreEqual(89, easySword.MaxHp);
            Assert.AreEqual(20, easySword.Atk);
            Assert.AreEqual(7, easySword.Def);

            Assert.AreEqual(105, normalSword.MaxHp);
            Assert.AreEqual(23, normalSword.Atk);
            Assert.AreEqual(8, normalSword.Def);

            Assert.AreEqual(121, hardSword.MaxHp);
            Assert.AreEqual(26, hardSword.Atk);
            Assert.AreEqual(9, hardSword.Def);
        }

        [Test]
        public void TriangleHunterAI_UnderHardDifficulty_ExhibitsSharperFocusThanEasy()
        {
            // Arrange — Low-HP finishable player Sword at (1,2) vs healthy counter-disadvantaged Axe at (2,2)
            BattleSession easySession = TestDataBuilder.CreateEmptySession(_balance, difficulty: DifficultyLevel.Easy);
            BattleSession hardSession = TestDataBuilder.CreateEmptySession(_balance, difficulty: DifficultyLevel.Hard);

            Unit easyVictim = _factory.CreateUnit("P1", Faction.Player, UnitClass.Sword, new HexCoord(1, 2));
            easyVictim.TakeDamage(95); // 10 HP left -> lethal for Lance
            Unit easyTank = _factory.CreateUnit("P2", Faction.Player, UnitClass.Axe, new HexCoord(3, 2));
            Unit easyActor = _factory.CreateUnit("E1", Faction.Enemy, UnitClass.Lance, new HexCoord(2, 2), AIType.TriangleHunter);
            easySession.RegisterUnit(easyVictim);
            easySession.RegisterUnit(easyTank);
            easySession.RegisterUnit(easyActor);

            Unit hardVictim = _factory.CreateUnit("P1", Faction.Player, UnitClass.Sword, new HexCoord(1, 2));
            hardVictim.TakeDamage(95);
            Unit hardTank = _factory.CreateUnit("P2", Faction.Player, UnitClass.Axe, new HexCoord(3, 2));
            Unit hardActor = _factory.CreateUnit("E1", Faction.Enemy, UnitClass.Lance, new HexCoord(2, 2), AIType.TriangleHunter);
            hardSession.RegisterUnit(hardVictim);
            hardSession.RegisterUnit(hardTank);
            hardSession.RegisterUnit(hardActor);

            var ai = new TriangleHunterAI(_ruleEngine, _pathfinder);

            // Act
            AIAction easyDecision = ai.DecideAction(easySession, easyActor);
            AIAction hardDecision = ai.DecideAction(hardSession, hardActor);

            // Assert — Hard yields strictly higher tactical attack utility score than Easy on the lethal finish target
            Assert.AreEqual(AIActionType.Attack, easyDecision.ActionType);
            Assert.AreEqual(AIActionType.Attack, hardDecision.ActionType);
            Assert.AreEqual(new HexCoord(1, 2), hardDecision.TargetCoord);
            Assert.Greater(hardDecision.EvaluationScore, easyDecision.EvaluationScore);
        }

        [Test]
        public void DefenseStructure_EnforcesHpInvariantsAndBlocksMovementPathfindingAndDeployment()
        {
            // Arrange — Stationary Keep at (0,2)
            var keepPos = new HexCoord(0, 2);
            LevelDefinition defLevel = CreateCustomDefenseLevel(keepPos, "Cổng Kiểm Thử", keepMaxHp: 200, keepDef: 10);
            var session = new BattleSession(defLevel, _balance, _factory.CreatePlayerTacticalSkills(), TurnPhase.SquadPrep);
            Unit player = _factory.CreateUnit("P01", Faction.Player, UnitClass.Sword, defLevel.PlayerSpawnTiles[0]);
            session.RegisterUnit(player);
            session.CaptureCurrentDeployment();

            // Act & Assert 1: Domain invariants on Keep HP
            DefenseStructure keep = session.DefenseStructure;
            Assert.IsNotNull(keep);
            Assert.AreEqual("Cổng Kiểm Thử", keep.DisplayName);
            Assert.AreEqual(200, keep.MaxHp);
            Assert.AreEqual(200, keep.CurrentHp);
            Assert.AreEqual(10, keep.Def);
            Assert.IsTrue(keep.IsAlive);
            Assert.IsFalse(keep.IsDestroyed);

            keep.TakeDamage(65);
            Assert.AreEqual(135, keep.CurrentHp);

            keep.TakeDamage(500);
            Assert.AreEqual(0, keep.CurrentHp);
            Assert.IsTrue(keep.IsDestroyed);
            Assert.IsFalse(keep.IsAlive);

            keep.RestoreHp(180);
            Assert.AreEqual(180, keep.CurrentHp);
            Assert.IsTrue(keep.IsAlive);

            Assert.Throws<SaveCorruptedException>(() => keep.RestoreHp(999));
            Assert.Throws<SaveCorruptedException>(() => keep.RestoreHp(-1));
            keep.RestoreHp(200);
            Assert.AreEqual(200, keep.CurrentHp);

            // Act & Assert 2: Deployment onto Keep tile throws InvalidMoveException
            Assert.Throws<InvalidMoveException>(() =>
                _moveValidator.ValidateDeploymentReposition(session, player, keepPos));

            // Act & Assert 3: Battle movement & Pathfinder reject alive Keep tile as OccupiedTile
            session.SetPhase(TurnPhase.PlayerPhase);
            MovePreview movePreview = _moveValidator.EvaluateMove(session, player, keepPos);
            IReadOnlyList<HexCoord> shortestPath = _pathfinder.FindShortestPath(session.Grid, player, keepPos);

            Assert.IsFalse(movePreview.CanMove);
            Assert.AreEqual(MoveBlockReason.OccupiedTile, movePreview.BlockReason);
            Assert.AreEqual(0, shortestPath.Count);
        }

        [Test]
        public void DefenseKeep_HandCalculatedDamageAndEnemySiegeTurn_TransitionsToDefeatAtZeroHp()
        {
            // Arrange — Keep at (0,4) has 22 HP, 10 DEF; enemy Axe (28 ATK, 2 MP) adjacent at (1,4) on Plain.
            // Hand calculation with 2 remaining MP:
            // mpFactor = 1.0 + 0.08 * 2 = 1.16 -> floor(28 * 1.16 = 32.48) = 32
            // damage = max(1, 32 - 10) = 22 -> hits 22 HP -> Keep becomes 0 HP -> Defeat!
            var keepPos = new HexCoord(0, 4);
            LevelDefinition defLevel = CreateCustomDefenseLevel(keepPos, "Thành Thất Thủ", keepMaxHp: 22, keepDef: 10);
            var session = new BattleSession(defLevel, _balance, _factory.CreatePlayerTacticalSkills(), TurnPhase.PlayerPhase);
            Unit playerGuard = _factory.CreateUnit("P01", Faction.Player, UnitClass.Shield, new HexCoord(0, 0));
            Unit siegeAxe = _factory.CreateUnit("E01", Faction.Enemy, UnitClass.Axe, new HexCoord(1, 4), AIType.Aggressive);
            session.RegisterUnit(playerGuard);
            session.RegisterUnit(siegeAxe);

            TurnManager turnManager = TestDataBuilder.CreateTurnManager(session, _balance, _ruleEngine, _pathfinder);
            var observer = new FakeGameObserver();
            turnManager.Subscribe(observer);

            // Act 1: Hand-verify formula directly
            int calculatedDmg = _ruleEngine.CalculateStructureAttackDamage(
                session,
                siegeAxe,
                siegeAxe.Position,
                session.DefenseStructure,
                skillDamageMultiplier: 1.0f,
                attackerRemainingMpOverride: 2);

            // Act 2: End player turn -> Enemy Axe sieges Keep to 0 HP -> Battle ends in Defeat!
            turnManager.EndPlayerTurn();

            // Assert
            Assert.AreEqual(22, calculatedDmg);
            Assert.AreEqual(0, session.DefenseStructure.CurrentHp);
            Assert.IsTrue(session.DefenseStructure.IsDestroyed);
            Assert.AreEqual(TurnPhase.Defeat, session.CurrentPhase);
            Assert.AreEqual(1, observer.BattleEndedEvents.Count);
            Assert.AreEqual(BattleOutcome.Defeat, observer.BattleEndedEvents[0].Outcome);
            Assert.That(observer.DefeatedUnitIds, Does.Contain(DefenseStructure.DefaultStructureId));
        }

        [Test]
        public void CooldownReadyTracking_CollectsJustReadySkillsOnTurnStart_AndConsumesWhenCast()
        {
            // Arrange — Sword P01 uses BladeFocusSkill (cooldown 3) and Player casts StoneBarrageSkill (cooldown 5)
            BattleSession session = TestDataBuilder.CreateEmptySession(_balance, initialPhase: TurnPhase.PlayerPhase);
            Unit sword = _factory.CreateUnit("P01", Faction.Player, UnitClass.Sword, new HexCoord(0, 1));
            Unit enemy = _factory.CreateUnit("E01", Faction.Enemy, UnitClass.Axe, new HexCoord(6, 5), AIType.Aggressive);
            session.RegisterUnit(sword);
            session.RegisterUnit(enemy);

            ISkill bladeFocus = sword.Skills[1];
            bladeFocus.RestoreState(cooldown: 1, usesUsed: 0);

            // Act 1: Start of player turn decrements cooldown 1 -> 0 and records RecentlyReadySkillKey
            IReadOnlyList<string> readyKeys = sword.TickTurnStartAndCollectReadySkills();
            session.RecordRecentlyReadySkills(sword.Id, readyKeys);

            bool markedBeforeCast = session.IsSkillRecentlyReady(sword.Id, bladeFocus.SkillId);
            bool hasAnyUnitReady = session.HasAnyRecentlyReadySkillForUnit(sword.Id);

            // Act 2: Player consumes the ready notification when using the skill
            session.ConsumeRecentlyReadySkill(sword.Id, bladeFocus.SkillId);
            bool markedAfterCast = session.IsSkillRecentlyReady(sword.Id, bladeFocus.SkillId);

            // Assert
            Assert.AreEqual(1, readyKeys.Count);
            Assert.IsTrue(bladeFocus.IsReady);
            Assert.IsTrue(markedBeforeCast);
            Assert.IsTrue(hasAnyUnitReady);
            Assert.IsFalse(markedAfterCast);
        }

        [Test]
        public void HighScoreService_ManagesIndependentTop10PerLevel_AndResetsOnlyTargetedLevel()
        {
            // Arrange — Submit 12 entries to level_01 and 2 entries to level_02
            var storage = new FakeSaveStorage();
            var service = new HighScoreService(storage);
            var timestamp = new DateTime(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);

            // Act
            for (int i = 1; i <= 12; i++)
            {
                service.SubmitScore(new HighScoreEntry($"P{i:D2}", "level_01", 1000 + i * 25, turnsUsed: 4, survivingUnits: 4, timestamp));
            }

            service.SubmitScore(new HighScoreEntry("M2_Best", "level_02", 2100, turnsUsed: 5, survivingUnits: 4, timestamp));
            service.SubmitScore(new HighScoreEntry("M2_Second", "level_02", 1800, turnsUsed: 6, survivingUnits: 3, timestamp));

            IReadOnlyList<HighScoreEntry> level1BeforeReset = service.GetTopScoresForLevel("level_01");
            IReadOnlyList<HighScoreEntry> level2BeforeReset = service.GetTopScoresForLevel("level_02");
            IReadOnlyDictionary<string, IReadOnlyList<HighScoreEntry>> grouped = service.GetTopScoresByLevel();

            // Reset only level_01
            service.ResetScoresForLevel("level_01");
            IReadOnlyList<HighScoreEntry> level1AfterReset = service.GetTopScoresForLevel("level_01");
            IReadOnlyList<HighScoreEntry> level2AfterReset = service.GetTopScoresForLevel("level_02");

            // Assert — Level 1 keeps strict Top 10 (1300 down to 1075), independent from Level 2
            Assert.AreEqual(10, level1BeforeReset.Count);
            Assert.AreEqual(1300, level1BeforeReset[0].Score);
            Assert.AreEqual(1075, level1BeforeReset[9].Score);
            Assert.AreEqual(2, level2BeforeReset.Count);
            Assert.AreEqual(2100, level2BeforeReset[0].Score);
            Assert.AreEqual(10, grouped["level_01"].Count);
            Assert.AreEqual(2, grouped["level_02"].Count);

            Assert.AreEqual(0, level1AfterReset.Count);
            Assert.AreEqual(2, level2AfterReset.Count);
            Assert.AreEqual("M2_Best", level2AfterReset[0].PlayerName);
        }

        [Test]
        public void ScoreCalculator_AppliesDifficultyMultiplierFromBalanceJson_HardGreaterThanNormalGreaterThanEasy()
        {
            // Arrange — Identical Victory conditions across Easy (0.80x), Normal (1.00x), Hard (1.50x):
            // BaseClear=750, Kills=3 (3*50=150), Survivors=4 (4*150=600), ParSaved=9-7=2 (2*100=200), Flanks=2 (2*30=60)
            // Hand-calculated RawScore = 750 + 150 + 600 + 200 + 60 = 1760
            // Hand-calculated TotalScore:
            //   Easy:   round(1760 * 0.80) = 1408
            //   Normal: round(1760 * 1.00) = 1760
            //   Hard:   round(1760 * 1.50) = 2640
            const int expectedRaw = 1760;
            const int expectedEasy = 1408;
            const int expectedNormal = 1760;
            const int expectedHard = 2640;

            BattleSession easySession = CreateScoredBattleSession(DifficultyLevel.Easy);
            BattleSession normalSession = CreateScoredBattleSession(DifficultyLevel.Normal);
            BattleSession hardSession = CreateScoredBattleSession(DifficultyLevel.Hard);
            var calculator = new ScoreCalculator(_balance);

            // Act
            ScoreBreakdown easyScore = calculator.Calculate(easySession, BattleOutcome.Victory);
            ScoreBreakdown normalScore = calculator.Calculate(normalSession, BattleOutcome.Victory);
            ScoreBreakdown hardScore = calculator.Calculate(hardSession, BattleOutcome.Victory);
            ScoreBreakdown hardDefeat = calculator.Calculate(hardSession, BattleOutcome.Defeat);
            string victorySummary = HudView.FormatVictorySummary(hardScore);

            // Assert
            Assert.AreEqual(expectedRaw, easyScore.RawScore);
            Assert.AreEqual(expectedRaw, normalScore.RawScore);
            Assert.AreEqual(expectedRaw, hardScore.RawScore);

            Assert.AreEqual(DifficultyLevel.Easy, easyScore.Difficulty);
            Assert.AreEqual(0.80f, easyScore.DifficultyMultiplier, 0.001f);
            Assert.AreEqual(expectedEasy, easyScore.TotalScore);

            Assert.AreEqual(DifficultyLevel.Normal, normalScore.Difficulty);
            Assert.AreEqual(1.00f, normalScore.DifficultyMultiplier, 0.001f);
            Assert.AreEqual(expectedNormal, normalScore.TotalScore);

            Assert.AreEqual(DifficultyLevel.Hard, hardScore.Difficulty);
            Assert.AreEqual(1.50f, hardScore.DifficultyMultiplier, 0.001f);
            Assert.AreEqual(expectedHard, hardScore.TotalScore);

            Assert.Greater(hardScore.TotalScore, normalScore.TotalScore);
            Assert.Greater(normalScore.TotalScore, easyScore.TotalScore);
            Assert.AreEqual(0, hardDefeat.TotalScore);

            Assert.IsTrue(victorySummary.Contains("Độ khó: Khó (x1.5 điểm)", StringComparison.Ordinal));
            Assert.IsTrue(victorySummary.Contains("1760", StringComparison.Ordinal));
            Assert.IsTrue(victorySummary.Contains("2640", StringComparison.Ordinal));
        }

        [Test]
        public void DefenseObjective_RequiresZeroEnemiesAndAliveStructure_NeverWinsOnTurnsOrLosesOnTurnCount()
        {
            // Arrange
            var keepPos = new HexCoord(0, 4);
            LevelDefinition defLevel = CreateCustomDefenseLevel(keepPos, "Cổng Thành Phía Bắc", keepMaxHp: 260, keepDef: 10);
            var session = new BattleSession(defLevel, _balance, _factory.CreatePlayerTacticalSkills(), TurnPhase.PlayerPhase);
            Unit player = _factory.CreateUnit("P01", Faction.Player, UnitClass.Shield, new HexCoord(0, 0));
            Unit enemy = _factory.CreateUnit("E01", Faction.Enemy, UnitClass.Axe, new HexCoord(4, 4), AIType.Aggressive);
            session.RegisterUnit(player);
            session.RegisterUnit(enemy);
            var evaluator = new VictoryEvaluator();

            // Act 1 — Round 20 with both Enemy alive and Keep alive -> Ongoing
            for (int r = 1; r < 20; r++)
            {
                session.AdvanceRound();
            }

            BattleOutcome round20Outcome = evaluator.Evaluate(session, isEndOfEnemyPhase: true);

            // Act 2 — Kill Enemy while Keep HP > 0 -> Victory
            enemy.TakeDamage(999);
            BattleOutcome victoryOutcome = evaluator.Evaluate(session, isEndOfEnemyPhase: false);

            // Act 3 — Player dies while Keep is alive -> Defeat
            player.TakeDamage(999);
            BattleOutcome defeatNoPlayersOutcome = evaluator.Evaluate(session, isEndOfEnemyPhase: false);

            // Assert
            Assert.AreEqual(BattleOutcome.Ongoing, round20Outcome);
            Assert.AreEqual(BattleOutcome.Victory, victoryOutcome);
            Assert.AreEqual(BattleOutcome.Defeat, defeatNoPlayersOutcome);
        }

        private BattleSession CreateScoredBattleSession(DifficultyLevel difficulty)
        {
            BattleSession session = TestDataBuilder.CreateEmptySession(
                _balance,
                parTurns: 9,
                baseClearScore: 750,
                difficulty: difficulty);
            session.RegisterUnit(_factory.CreateUnit("P1", Faction.Player, UnitClass.Sword, new HexCoord(0, 0)));
            session.RegisterUnit(_factory.CreateUnit("P2", Faction.Player, UnitClass.Axe, new HexCoord(0, 1)));
            session.RegisterUnit(_factory.CreateUnit("P3", Faction.Player, UnitClass.Lance, new HexCoord(0, 2)));
            session.RegisterUnit(_factory.CreateUnit("P4", Faction.Player, UnitClass.Archer, new HexCoord(0, 3)));
            for (int r = 1; r < 7; r++)
            {
                session.AdvanceRound();
            }

            session.Metrics.Restore(kills: 3, flanks: 2);
            return session;
        }

        private static LevelDefinition CreateCustomDefenseLevel(
            HexCoord keepPos,
            string keepName,
            int keepMaxHp,
            int keepDef)
        {
            var spawns = new[]
            {
                HexCoord.FromOddR(0, 0),
                HexCoord.FromOddR(0, 1)
            };
            var enemies = new[]
            {
                new EnemySpawnDefinition("E01", UnitClass.Axe, AIType.Aggressive, new HexCoord(1, 4), 1.0f)
            };
            var defenseObjective = new DefenseObjectiveDefinition(keepName, keepMaxHp, keepDef);

            return new LevelDefinition(
                "1.0",
                "level_test_keep",
                5,
                keepName,
                11,
                8,
                spawns.Length,
                ObjectiveType.Defense,
                parTurns: 10,
                baseClearScore: 1000,
                defensePoint: keepPos,
                playerSpawnTiles: spawns,
                specialTiles: Array.Empty<SpecialTileDefinition>(),
                enemies: enemies,
                defenseObjective: defenseObjective);
        }
    }
}
