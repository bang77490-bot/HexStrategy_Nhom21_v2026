using System;
using System.Collections.Generic;
using System.IO;
using HexStrategy.App.View;
using HexStrategy.Core.Entities;
using HexStrategy.Core.Interfaces;
using HexStrategy.Core.Patterns;
using HexStrategy.Core.Rules;
using HexStrategy.Data;
using HexStrategy.Tests.EditMode.Fakes;
using NUnit.Framework;

namespace HexStrategy.Tests.EditMode.IntegrationTests
{
    /// <summary>
    /// Regression tests directly linked to Bug Log entries (BUG-01..BUG-05) in docs/04_KiemThu_Playtest_BugLog.md.
    /// Each test follows strict AAA with hand-calculated expected values.
    /// </summary>
    [TestFixture]
    public sealed class RegressionAndBugFixTests
    {
        private BalanceConfig _balance;
        private RuleEngine _ruleEngine;
        private UnitFactory _factory;
        private string _tempPersistentDir;

        [SetUp]
        public void SetUp()
        {
            _balance = TestDataBuilder.CreateStandardBalance();
            _ruleEngine = new RuleEngine(_balance);
            _factory = new UnitFactory(_balance, _ruleEngine);
            _tempPersistentDir = Path.Combine(Path.GetTempPath(), "IronHex_Reg_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_tempPersistentDir);
        }

        [TearDown]
        public void TearDown()
        {
            if (!string.IsNullOrEmpty(_tempPersistentDir) && Directory.Exists(_tempPersistentDir))
            {
                Directory.Delete(_tempPersistentDir, recursive: true);
            }
        }

        [Test]
        public void BUG01_MaxTurnLimitDefeat_TriggersExactlyAtEndOfEnemyPhaseOnFinalRound()
        {
            // Arrange — Elimination level with maxTurnLimit = 2.
            // Round 1 end -> Ongoing; Round 2 end (after EnemyPhase) -> Defeat with 0 score.
            BattleSession session = TestDataBuilder.CreateEmptySession(
                _balance,
                objectiveType: ObjectiveType.Elimination,
                parTurns: 1,
                maxTurnLimit: 2,
                baseClearScore: 500);
            Unit player = _factory.CreateUnit("P01", Faction.Player, UnitClass.Sword, new HexCoord(0, 2));
            Unit enemy = _factory.CreateUnit("E01", Faction.Enemy, UnitClass.Axe, new HexCoord(8, 2), AIType.Aggressive);
            session.RegisterUnit(player);
            session.RegisterUnit(enemy);

            var passiveAI = new FakeAIStrategy();
            var aiMap = new Dictionary<AIType, IAIStrategy>
            {
                [AIType.Aggressive] = passiveAI,
                [AIType.TriangleHunter] = passiveAI,
                [AIType.Boss] = passiveAI
            };
            TurnManager turnManager = TestDataBuilder.CreateTurnManager(session, _balance, _ruleEngine, aiOverride: aiMap);
            var observer = new FakeGameObserver();
            turnManager.Subscribe(observer);

            // Act — End Round 1 (still Ongoing, advances to Round 2), then end Round 2 (reaches maxTurnLimit -> Defeat)
            turnManager.StartBattle();
            turnManager.EndPlayerTurn();
            TurnPhase phaseAfterRound1 = session.CurrentPhase;
            int roundAfterRound1 = session.CurrentRound;

            turnManager.EndPlayerTurn();

            // Assert
            Assert.AreEqual(TurnPhase.PlayerPhase, phaseAfterRound1);
            Assert.AreEqual(2, roundAfterRound1);
            Assert.AreEqual(TurnPhase.Defeat, session.CurrentPhase);
            Assert.AreEqual(1, observer.BattleEndedEvents.Count);
            Assert.AreEqual(BattleOutcome.Defeat, observer.BattleEndedEvents[0].Outcome);
            Assert.AreEqual(0, observer.BattleEndedEvents[0].Breakdown.TotalScore);
        }

        [Test]
        public void BUG02_BalanceConfigCanMeleeCounterFalse_DisablesCounterattackWithoutCodeRecompile()
        {
            // Arrange — Clone standard balance but override Sword's canMeleeCounter = false (simulating JSON edit)
            var modifiedUnits = new Dictionary<UnitClass, UnitClassConfig>(_balance.Units);
            UnitClassConfig baseSword = _balance.GetUnitClassConfig(UnitClass.Sword);
            modifiedUnits[UnitClass.Sword] = new UnitClassConfig(
                baseSword.UnitClass,
                baseSword.WeaponType,
                baseSword.MaxHp,
                baseSword.Atk,
                baseSword.Def,
                baseSword.MovePoints,
                baseSword.MinRange,
                baseSword.MaxRange,
                canMeleeCounter: false,
                baseSword.Skills);

            var customBalance = new BalanceConfig(
                _balance.SchemaVersion,
                _balance.Combat,
                _balance.Scoring,
                _balance.Terrains,
                _balance.Skills,
                modifiedUnits,
                _balance.PlayerTacticalSkills);
            var customRuleEngine = new RuleEngine(customBalance);
            var customFactory = new UnitFactory(customBalance, customRuleEngine);

            BattleSession session = TestDataBuilder.CreateEmptySession(customBalance);
            Unit attacker = customFactory.CreateUnit("P01", Faction.Player, UnitClass.Lance, new HexCoord(2, 2));
            Unit defenderSword = customFactory.CreateUnit("E01", Faction.Enemy, UnitClass.Sword, new HexCoord(3, 2), AIType.Aggressive);
            session.RegisterUnit(attacker);
            session.RegisterUnit(defenderSword);

            // Hand calculation: Lance (Atk 24 * 1.25 * 1.24 = 37.2 -> 37) - Sword Def 8 = 29 primary; counter = 0 (disabled by config)
            const int expectedPrimaryDamage = 29;

            // Act
            CombatPreview preview = customRuleEngine.CalculateAttackPreview(session, attacker, attacker.Position, defenderSword);
            CombatResolution result = customRuleEngine.ResolveAttack(session, attacker, defenderSword);

            // Assert
            Assert.IsFalse(defenderSword.CanMeleeCounter);
            Assert.IsFalse(preview.WillTriggerCounter);
            Assert.AreEqual(0, preview.ExpectedCounterDamage);
            Assert.AreEqual(expectedPrimaryDamage, result.PrimaryDamage);
            Assert.AreEqual(0, result.CounterDamage);
            Assert.IsFalse(result.CounterTriggered);
            Assert.AreEqual(110, attacker.CurrentHp);
            Assert.AreEqual(76, defenderSword.CurrentHp); // 105 - 29
        }

        [Test]
        public void BUG03_TacticalAoESkills_InheritSharedTacticalAoESkillBaseAndEnforceDistinctConfigs()
        {
            // Arrange
            BattleSession session = TestDataBuilder.CreateEmptySession(_balance);
            Unit player = _factory.CreateUnit("P01", Faction.Player, UnitClass.Sword, new HexCoord(0, 2));
            Unit enemyAtDist7 = _factory.CreateUnit("E01", Faction.Enemy, UnitClass.Sword, new HexCoord(7, 2), AIType.Aggressive);
            session.RegisterUnit(player);
            session.RegisterUnit(enemyAtDist7);

            ISkill stoneBarrage = session.GetPlayerTacticalSkillById("StoneBarrageSkill");
            ISkill fireVolley = session.GetPlayerTacticalSkillById("FireArrowVolleySkill");

            // Hand calculation: dist((0,2),(7,2)) = 7 -> StoneBarrage (maxRange=6) CANNOT target (7,2),
            // while FireArrowVolley (maxRange=7, baseDamage=21) CAN hit Sword (Def 8): 21 - 8 = 13 dmg.
            const int expectedFireDamage = 13;

            // Act
            bool stoneCanHitDist7 = stoneBarrage.CanExecute(session, null, new HexCoord(7, 2));
            bool fireCanHitDist7 = fireVolley.CanExecute(session, null, new HexCoord(7, 2));
            SkillExecutionResult fireResult = fireVolley.Execute(session, null, new HexCoord(7, 2));

            // Assert
            Assert.IsInstanceOf<TacticalAoESkillBase>(stoneBarrage);
            Assert.IsInstanceOf<TacticalAoESkillBase>(fireVolley);
            Assert.IsFalse(stoneCanHitDist7);
            Assert.IsTrue(fireCanHitDist7);
            Assert.AreEqual(expectedFireDamage, fireResult.SkillDamage);
            Assert.AreEqual(92, enemyAtDist7.CurrentHp); // 105 - 13
            Assert.AreEqual(4, fireVolley.CurrentCooldown);
        }

        [Test]
        public void BUG04_SaveLoadRoundTrip_PreservesPartialRemainingMovePointsAndHasMovedFlag()
        {
            // Arrange — Player Sword starts at (1,2) with 3 MP, moves 1 Plain tile to (2,2) -> RemainingMP = 2/3, HasMoved = true, HasActed = false.
            // Place Forest at (3,2) [costs 2 MP] and Plain at (4,2) [costs 1 MP -> total 3 MP from (2,2)].
            var specials = new[]
            {
                new SpecialTileDefinition(new HexCoord(3, 2), TerrainType.Forest)
            };
            LevelDefinition level = TestDataBuilder.CreateCustomLevel(specialTiles: specials);
            var session = new BattleSession(level, _balance, _factory.CreatePlayerTacticalSkills());
            Unit sword = _factory.CreateUnit("P01", Faction.Player, UnitClass.Sword, new HexCoord(1, 2));
            Unit enemy = _factory.CreateUnit("E01", Faction.Enemy, UnitClass.Axe, new HexCoord(6, 2), AIType.Aggressive);
            session.RegisterUnit(sword);
            session.RegisterUnit(enemy);

            TurnManager turnManager = TestDataBuilder.CreateTurnManager(session, _balance, _ruleEngine);
            turnManager.ExecutePlayerMove("P01", new HexCoord(2, 2));

            var storage = new JsonSaveStorage(_tempPersistentDir);

            // Act
            BattleSnapshot saved = session.CreateSnapshot(unlockedLevelIndex: 1, campaignTotalScore: 0);
            storage.SaveBattle(saved);
            BattleSnapshot loaded = storage.LoadBattle();
            BattleSession restored = BattleSession.FromSnapshot(level, _balance, loaded, _factory);
            Unit restoredSword = restored.GetUnitById("P01");
            TurnManager restoredTurnManager = TestDataBuilder.CreateTurnManager(restored, _balance, _ruleEngine);

            // Assert — Partial movement state preserved 100%: 2/3 MP left, can enter Forest (2 MP) -> 0/3 MP, cannot exceed 2 MP!
            Assert.AreEqual(new HexCoord(2, 2), restoredSword.Position);
            Assert.AreEqual(3, restoredSword.MovePoints);
            Assert.AreEqual(2, restoredSword.RemainingMovePoints);
            Assert.IsTrue(restoredSword.HasMoved);
            Assert.IsFalse(restoredSword.HasActed);
            Assert.Throws<HexStrategy.Core.Exceptions.InvalidMoveException>(() =>
                restoredTurnManager.ExecutePlayerMove("P01", new HexCoord(4, 2))); // Forest(2)+Plain(1)=3 > 2 MP remaining

            restoredTurnManager.ExecutePlayerMove("P01", new HexCoord(3, 2)); // Spends remaining 2 MP on Forest
            Assert.AreEqual(0, restoredSword.RemainingMovePoints);
            Assert.IsFalse(restoredSword.CanMoveMore);
        }

        [Test]
        public void BUG05_HudVictorySummary_OmitsObsoleteZeroCollisionLineAndPreservesActiveScores()
        {
            // Arrange — Typical victory breakdown (Collision mechanism fully removed after PushSkill deprecation)
            var cleanVictory = new ScoreBreakdown(
                baseClearScore: 500,
                killScore: 200,
                survivalScore: 600,
                parTurnScore: 300,
                flankScore: 60);

            // Act
            string formatted = HudView.FormatVictorySummary(cleanVictory);

            // Assert — Hand-calculated total: 500 + 200 + 600 + 300 + 60 = 1660; zero obsolete Collision line
            Assert.IsFalse(formatted.Contains("Collision", StringComparison.OrdinalIgnoreCase));
            Assert.IsTrue(formatted.Contains("+500", StringComparison.Ordinal));
            Assert.IsTrue(formatted.Contains("+200", StringComparison.Ordinal));
            Assert.IsTrue(formatted.Contains("+600", StringComparison.Ordinal));
            Assert.IsTrue(formatted.Contains("+300", StringComparison.Ordinal));
            Assert.IsTrue(formatted.Contains("+60", StringComparison.Ordinal));
            Assert.IsTrue(formatted.Contains("1660", StringComparison.Ordinal));
        }
    }
}
