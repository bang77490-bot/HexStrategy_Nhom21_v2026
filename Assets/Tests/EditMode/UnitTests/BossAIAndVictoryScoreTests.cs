using System;
using System.Collections.Generic;
using HexStrategy.Core.AI;
using HexStrategy.Core.Entities;
using HexStrategy.Core.Patterns;
using HexStrategy.Core.Rules;
using HexStrategy.Tests.EditMode.Fakes;
using NUnit.Framework;

namespace HexStrategy.Tests.EditMode.UnitTests
{
    [TestFixture]
    public sealed class BossAIAndVictoryScoreTests
    {
        private BalanceConfig _balance;
        private RuleEngine _ruleEngine;
        private Pathfinder _pathfinder;
        private UnitFactory _factory;

        [SetUp]
        public void SetUp()
        {
            _balance = TestDataBuilder.CreateStandardBalance();
            _ruleEngine = new RuleEngine(_balance);
            _pathfinder = new Pathfinder();
            _factory = new UnitFactory(_balance, _ruleEngine);
        }

        [Test]
        public void BossUnit_EnragesStrictlyWhenCurrentHpTimes2LessOrEqualMaxHp_WithOneWayLock()
        {
            // Arrange — Boss MaxHp = 260, threshold = 50% (<= 130 HP)
            Unit boss = _factory.CreateUnit("B01", Faction.Enemy, UnitClass.Boss, new HexCoord(3, 2), AIType.Boss);

            // Act — Reduce to 131 HP (131 * 2 = 262 > 260 -> still Phase 1)
            boss.TakeDamage(129);
            bool enragedAt131 = boss.IsEnragedPhase;

            // Act — Reduce by 1 more to 130 HP (130 * 2 = 260 <= 260 -> Phase 2 triggers!)
            boss.TakeDamage(1);
            bool enragedAt130 = boss.IsEnragedPhase;

            // Act — Even if healed back to 155 HP, one-way lock preserves Phase 2
            boss.Heal(25);
            bool enragedAfterHeal = boss.IsEnragedPhase;

            // Assert
            Assert.IsFalse(enragedAt131);
            Assert.IsTrue(enragedAt130);
            Assert.IsTrue(enragedAfterHeal);
        }

        [Test]
        public void BossAI_SwitchesFromOffensivePhase1ToGuardAndFinisherPriorityInPhase2()
        {
            // Arrange — Boss at (3,2) adjacent to full-HP Shield at (2,2) and Archer at (4,2)
            BattleSession session = TestDataBuilder.CreateEmptySession(_balance, objectiveType: ObjectiveType.BossKill);
            Unit boss = _factory.CreateUnit("B01", Faction.Enemy, UnitClass.Boss, new HexCoord(3, 2), AIType.Boss);
            Unit shield = _factory.CreateUnit("P1", Faction.Player, UnitClass.Shield, new HexCoord(2, 2));
            Unit archer = _factory.CreateUnit("P2", Faction.Player, UnitClass.Archer, new HexCoord(4, 2));
            session.RegisterUnit(boss);
            session.RegisterUnit(shield);
            session.RegisterUnit(archer);

            var bossAI = new BossAI(_ruleEngine, _pathfinder);

            // Act — Phase 1 (260/260 HP): Boss should NOT choose GuardSkill (scores -1 in Phase 1)
            AIAction phase1Action = bossAI.DecideAction(session, boss);

            // Act — Trigger Phase 2 (130/260 HP): Boss immediately prioritizes GuardSkill (+140 score)
            boss.TakeDamage(130);
            AIAction phase2GuardAction = bossAI.DecideAction(session, boss);

            // Act — After Guard is already active, Phase 2 Boss prioritizes Archer (!CanMeleeCounter bonus + no counter)
            boss.ApplyBuff(new StatusBuff(BuffType.Guarding, 0.40f, 1));
            AIAction phase2FollowUpAction = bossAI.DecideAction(session, boss);

            // Assert
            Assert.IsFalse(phase1Action.ActionType == AIActionType.UseSkill && phase1Action.SkillId == "GuardSkill");
            Assert.AreEqual(AIActionType.UseSkill, phase2GuardAction.ActionType);
            Assert.AreEqual("GuardSkill", phase2GuardAction.SkillId);
            Assert.AreEqual(new HexCoord(4, 2), phase2FollowUpAction.TargetCoord); // Targets vulnerable Archer over Shield
        }

        [Test]
        public void TriangleHunterAI_PrefersWeaponTriangleAdvantageTargetOverDisadvantage()
        {
            // Arrange — Enemy Sword at (2,2) can attack equidistant Player Axe at (1,2) [Advantage] or Player Lance at (3,2) [Disadvantage]
            BattleSession session = TestDataBuilder.CreateEmptySession(_balance);
            Unit enemySword = _factory.CreateUnit("E01", Faction.Enemy, UnitClass.Sword, new HexCoord(2, 2), AIType.TriangleHunter);
            Unit playerAxe = _factory.CreateUnit("P1", Faction.Player, UnitClass.Axe, new HexCoord(1, 2));
            Unit playerLance = _factory.CreateUnit("P2", Faction.Player, UnitClass.Lance, new HexCoord(3, 2));
            session.RegisterUnit(enemySword);
            session.RegisterUnit(playerAxe);
            session.RegisterUnit(playerLance);

            var hunterAI = new TriangleHunterAI(_ruleEngine, _pathfinder);

            // Act
            AIAction action = hunterAI.DecideAction(session, enemySword);

            // Assert
            Assert.AreEqual(AIActionType.Attack, action.ActionType);
            Assert.AreEqual(new HexCoord(1, 2), action.TargetCoord); // Hunts Axe (Sword > Axe)
        }

        [Test]
        public void VictoryEvaluator_SimultaneousMutualKill_AlwaysPrioritizesDefeatPerRuleR10()
        {
            // Arrange — Last Player & Boss both at 0 HP simultaneously
            BattleSession session = TestDataBuilder.CreateEmptySession(_balance, objectiveType: ObjectiveType.BossKill);
            Unit player = _factory.CreateUnit("P1", Faction.Player, UnitClass.Sword, new HexCoord(1, 2));
            Unit boss = _factory.CreateUnit("B01", Faction.Enemy, UnitClass.Boss, new HexCoord(2, 2), AIType.Boss);
            session.RegisterUnit(player);
            session.RegisterUnit(boss);
            player.TakeDamage(999);
            boss.TakeDamage(999);
            var evaluator = new VictoryEvaluator();

            // Act
            BattleOutcome outcome = evaluator.Evaluate(session, isEndOfEnemyPhase: false);

            // Assert — R10 precedence #1: AlivePlayers == 0 -> Defeat even though Boss is also dead
            Assert.AreEqual(BattleOutcome.Defeat, outcome);
        }

        [Test]
        public void VictoryEvaluator_HandlesDefenseCaptureDefenseSurvivalAndBossKillObjectives()
        {
            // Arrange — Defense scenario (hold (0,2) for 6 turns)
            HexCoord defPoint = new HexCoord(0, 2);
            BattleSession defSession = TestDataBuilder.CreateEmptySession(
                _balance,
                objectiveType: ObjectiveType.Defense,
                targetTurns: 6,
                maxTurnLimit: 6,
                defensePoint: defPoint);
            Unit defender = _factory.CreateUnit("P1", Faction.Player, UnitClass.Shield, new HexCoord(1, 2));
            Unit invader = _factory.CreateUnit("E1", Faction.Enemy, UnitClass.Axe, new HexCoord(4, 2), AIType.Aggressive);
            defSession.RegisterUnit(defender);
            defSession.RegisterUnit(invader);
            var evaluator = new VictoryEvaluator();

            // Act — Survive to end of round 6 without capture -> Victory
            for (int r = 1; r < 6; r++) defSession.AdvanceRound();
            BattleOutcome survivedOutcome = evaluator.Evaluate(defSession, isEndOfEnemyPhase: true);

            // Act — Enemy moves onto defensePoint -> Defeat
            defSession.Grid.MoveUnit(invader, defPoint);
            invader.ForceDisplaceTo(defPoint);
            BattleOutcome capturedOutcome = evaluator.Evaluate(defSession, isEndOfEnemyPhase: false);

            // Arrange — BossKill with minion still alive
            BattleSession bossSession = TestDataBuilder.CreateEmptySession(_balance, objectiveType: ObjectiveType.BossKill);
            Unit p1 = _factory.CreateUnit("P1", Faction.Player, UnitClass.Sword, new HexCoord(1, 2));
            Unit boss = _factory.CreateUnit("B01", Faction.Enemy, UnitClass.Boss, new HexCoord(3, 2), AIType.Boss);
            Unit minion = _factory.CreateUnit("E01", Faction.Enemy, UnitClass.Axe, new HexCoord(4, 2), AIType.Aggressive);
            bossSession.RegisterUnit(p1);
            bossSession.RegisterUnit(boss);
            bossSession.RegisterUnit(minion);
            boss.TakeDamage(999);
            BattleOutcome bossKillOutcome = evaluator.Evaluate(bossSession, isEndOfEnemyPhase: false);

            // Assert
            Assert.AreEqual(BattleOutcome.Victory, survivedOutcome);
            Assert.AreEqual(BattleOutcome.Defeat, capturedOutcome);
            Assert.AreEqual(BattleOutcome.Victory, bossKillOutcome);
        }

        [Test]
        public void ScoreCalculatorAndHighScoreService_MatchHandCalculatedR11FormulaAndTieBreaking()
        {
            // Arrange — BaseClear=750, ParTurns=9, Round=7 (2 saved), 3 kills, 4 survivors, 2 flanks, 1 collision
            BattleSession session = TestDataBuilder.CreateEmptySession(
                _balance,
                parTurns: 9,
                maxTurnLimit: 13,
                baseClearScore: 750);
            session.RegisterUnit(_factory.CreateUnit("P1", Faction.Player, UnitClass.Sword, new HexCoord(0, 0)));
            session.RegisterUnit(_factory.CreateUnit("P2", Faction.Player, UnitClass.Axe, new HexCoord(0, 1)));
            session.RegisterUnit(_factory.CreateUnit("P3", Faction.Player, UnitClass.Lance, new HexCoord(0, 2)));
            session.RegisterUnit(_factory.CreateUnit("P4", Faction.Player, UnitClass.Archer, new HexCoord(0, 3)));
            for (int r = 1; r < 7; r++) session.AdvanceRound(); // CurrentRound = 7
            session.Metrics.Restore(kills: 3, flanks: 2, collisions: 1);

            var calculator = new ScoreCalculator(_balance);
            var storage = new FakeSaveStorage();
            var highScoreService = new HighScoreService(storage);

            // Hand calculation:
            // Base=750 + Kills(3*50=150) + Survivors(4*150=600) + ParSaved((9-7)*100=200) + Flank(2*30=60) + Collision(1*40=40) = 1800
            const int expectedTotal = 1800;

            // Act
            ScoreBreakdown victoryScore = calculator.Calculate(session, BattleOutcome.Victory);
            ScoreBreakdown defeatScore = calculator.Calculate(session, BattleOutcome.Defeat);

            DateTime t1 = new DateTime(2026, 11, 20, 10, 0, 0, DateTimeKind.Utc);
            DateTime t2 = new DateTime(2026, 11, 20, 12, 0, 0, DateTimeKind.Utc);
            highScoreService.SubmitScore(new HighScoreEntry("SlowTie", "level_03", 1800, turnsUsed: 8, survivingUnits: 4, t1));
            highScoreService.SubmitScore(new HighScoreEntry("FastOld", "level_03", 1800, turnsUsed: 7, survivingUnits: 4, t1));
            highScoreService.SubmitScore(new HighScoreEntry("FastNew", "level_03", 1800, turnsUsed: 7, survivingUnits: 4, t2));
            IReadOnlyList<HighScoreEntry> ranking = highScoreService.GetTopScores();

            // Assert
            Assert.AreEqual(750, victoryScore.BaseClearScore);
            Assert.AreEqual(150, victoryScore.KillScore);
            Assert.AreEqual(600, victoryScore.SurvivalScore);
            Assert.AreEqual(200, victoryScore.ParTurnScore);
            Assert.AreEqual(60, victoryScore.FlankScore);
            Assert.AreEqual(40, victoryScore.CollisionScore);
            Assert.AreEqual(expectedTotal, victoryScore.TotalScore);
            Assert.AreEqual(0, defeatScore.TotalScore);

            // Tie-breaking: same score -> fewer turns (7 < 8) -> newer achievedAt (t2 > t1)
            Assert.AreEqual("FastNew", ranking[0].PlayerName);
            Assert.AreEqual("FastOld", ranking[1].PlayerName);
            Assert.AreEqual("SlowTie", ranking[2].PlayerName);
        }
    }
}
