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
            // Arrange — Boss MaxHp = 280, threshold = 50% (<= 140 HP)
            Unit boss = _factory.CreateUnit("B01", Faction.Enemy, UnitClass.Boss, new HexCoord(3, 2), AIType.Boss);

            // Act — Reduce to 141 HP (141 * 2 = 282 > 280 -> still Phase 1)
            boss.TakeDamage(139);
            bool enragedAt141 = boss.IsEnragedPhase;

            // Act — Reduce by 1 more to 140 HP (140 * 2 = 280 <= 280 -> Phase 2 triggers!)
            boss.TakeDamage(1);
            bool enragedAt140 = boss.IsEnragedPhase;

            // Act — Even if healed back to 165 HP, one-way lock preserves Phase 2
            boss.Heal(25);
            bool enragedAfterHeal = boss.IsEnragedPhase;

            // Assert
            Assert.IsFalse(enragedAt141);
            Assert.IsTrue(enragedAt140);
            Assert.IsTrue(enragedAfterHeal);
        }

        [Test]
        public void BossAI_SwitchesFromOffensivePhase1ToPhase2SiegeQuakeHealAndArcherFinisher()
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

            // Act — Phase 1 (270/270 HP): Boss should NOT waste its 1-time HealSkill
            AIAction phase1Action = bossAI.DecideAction(session, boss);

            // Act — Trigger Phase 2 (140/280 HP): Boss prioritizes SiegeQuakeSkill (fortification + AoE)
            boss.TakeDamage(140);
            AIAction phase2QuakeAction = bossAI.DecideAction(session, boss);

            // Act — With SiegeQuake on cooldown & Guard active, Phase 2 Boss prioritizes Archer (!CanMeleeCounter bonus)
            boss.ApplyBuff(new StatusBuff(BuffType.Guarding, 0.35f, 1, defenseBonus: 4));
            boss.GetSkillById("SiegeQuakeSkill").RestoreState(3, 1);
            AIAction phase2FollowUpAction = bossAI.DecideAction(session, boss);

            // Assert
            Assert.IsFalse(phase1Action.ActionType == AIActionType.UseSkill && phase1Action.SkillId == "HealSkill");
            Assert.AreEqual(AIActionType.UseSkill, phase2QuakeAction.ActionType);
            Assert.AreEqual("SiegeQuakeSkill", phase2QuakeAction.SkillId);
            Assert.AreEqual(AIActionType.Attack, phase2FollowUpAction.ActionType);
            Assert.AreEqual(new HexCoord(4, 2), phase2FollowUpAction.TargetCoord);
        }

        [Test]
        public void TriangleHunterAI_PrefersWeaponTriangleAdvantageTargetOverDisadvantage()
        {
            // Arrange — Enemy Sword at (2,2) with BladeFocusSkill on CD can attack equidistant Player Axe at (1,2) [Advantage]
            // or Player Lance at (3,2) [Disadvantage]
            BattleSession session = TestDataBuilder.CreateEmptySession(_balance);
            Unit enemySword = _factory.CreateUnit("E01", Faction.Enemy, UnitClass.Sword, new HexCoord(2, 2), AIType.TriangleHunter);
            enemySword.GetSkillById("BladeFocusSkill").RestoreState(3, 1);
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
        public void DefenseObjectiveAI_BothAggressiveAndTriangleHunter_PrioritizeSiegingDefenseKeep()
        {
            // Arrange — Stationary Defense Keep at (0,4) within 1-step siege reach of enemy Lance (2,4),
            // even while a Player Shield tries to distract from behind at (4,4).
            HexCoord defensePoint = new HexCoord(0, 4);
            BattleSession session = TestDataBuilder.CreateEmptySession(
                _balance,
                objectiveType: ObjectiveType.Defense,
                defensePoint: defensePoint);
            Unit distractor = _factory.CreateUnit("P1", Faction.Player, UnitClass.Shield, new HexCoord(4, 4));
            Unit hunter = _factory.CreateUnit("E1", Faction.Enemy, UnitClass.Lance, new HexCoord(2, 4), AIType.TriangleHunter);
            session.RegisterUnit(distractor);
            session.RegisterUnit(hunter);

            var hunterAI = new TriangleHunterAI(_ruleEngine, _pathfinder);
            var aggressiveAI = new AggressiveAI(_ruleEngine, _pathfinder);

            // Act
            AIAction hunterAction = hunterAI.DecideAction(session, hunter);
            AIAction aggressiveAction = aggressiveAI.DecideAction(session, hunter);

            // Assert — Both AIs advance adjacent to Keep and attack the DefenseStructure directly!
            Assert.AreEqual(AIActionType.Attack, hunterAction.ActionType);
            Assert.AreEqual(defensePoint, hunterAction.TargetCoord);
            Assert.AreEqual(1, hunterAction.MoveDestination.DistanceTo(defensePoint));

            Assert.AreEqual(AIActionType.Attack, aggressiveAction.ActionType);
            Assert.AreEqual(defensePoint, aggressiveAction.TargetCoord);
            Assert.AreEqual(1, aggressiveAction.MoveDestination.DistanceTo(defensePoint));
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
        public void VictoryEvaluator_HandlesDefenseObjectiveEliminationVictoryKeepDestructionDefeatAndBossKill()
        {
            // Arrange — Defense scenario (Keep at (0,2); victory requires EnemyCount == 0 AND StructureHP > 0)
            HexCoord defPoint = new HexCoord(0, 2);
            BattleSession defSession = TestDataBuilder.CreateEmptySession(
                _balance,
                objectiveType: ObjectiveType.Defense,
                defensePoint: defPoint);
            Unit defender = _factory.CreateUnit("P1", Faction.Player, UnitClass.Shield, new HexCoord(1, 2));
            Unit invader = _factory.CreateUnit("E1", Faction.Enemy, UnitClass.Axe, new HexCoord(4, 2), AIType.Aggressive);
            defSession.RegisterUnit(defender);
            defSession.RegisterUnit(invader);
            var evaluator = new VictoryEvaluator();

            // Act 1 — Advance to Round 15 with Keep HP > 0 while enemy STILL ALIVE -> Ongoing (no survival win!)
            for (int r = 1; r < 15; r++) defSession.AdvanceRound();
            BattleOutcome ongoingWithEnemyAlive = evaluator.Evaluate(defSession, isEndOfEnemyPhase: true);

            // Act 2 — Eliminate all enemies while Keep HP > 0 -> Victory!
            invader.TakeDamage(999);
            BattleOutcome clearedWithKeepAlive = evaluator.Evaluate(defSession, isEndOfEnemyPhase: false);

            // Act 3 — Keep HP reduced to 0 (even with enemies dead) -> Defeat!
            defSession.DefenseStructure.TakeDamage(defSession.DefenseStructure.MaxHp);
            BattleOutcome destroyedOutcome = evaluator.Evaluate(defSession, isEndOfEnemyPhase: false);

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
            Assert.AreEqual(BattleOutcome.Ongoing, ongoingWithEnemyAlive);
            Assert.AreEqual(BattleOutcome.Victory, clearedWithKeepAlive);
            Assert.AreEqual(BattleOutcome.Defeat, destroyedOutcome);
            Assert.AreEqual(BattleOutcome.Victory, bossKillOutcome);
        }

        [Test]
        public void ScoreCalculatorAndHighScoreService_MatchHandCalculatedR11FormulaAndTieBreaking()
        {
            // Arrange — BaseClear=750, ParTurns=9, Round=7 (2 saved), 3 kills, 4 survivors, 2 flanks
            BattleSession session = TestDataBuilder.CreateEmptySession(
                _balance,
                parTurns: 9,
                baseClearScore: 750);
            session.RegisterUnit(_factory.CreateUnit("P1", Faction.Player, UnitClass.Sword, new HexCoord(0, 0)));
            session.RegisterUnit(_factory.CreateUnit("P2", Faction.Player, UnitClass.Axe, new HexCoord(0, 1)));
            session.RegisterUnit(_factory.CreateUnit("P3", Faction.Player, UnitClass.Lance, new HexCoord(0, 2)));
            session.RegisterUnit(_factory.CreateUnit("P4", Faction.Player, UnitClass.Archer, new HexCoord(0, 3)));
            for (int r = 1; r < 7; r++) session.AdvanceRound();
            session.Metrics.Restore(kills: 3, flanks: 2);

            var calculator = new ScoreCalculator(_balance);
            var storage = new FakeSaveStorage();
            var highScoreService = new HighScoreService(storage);

            // Hand calculation:
            // Base=750 + Kills(3*50=150) + Survivors(4*150=600) + ParSaved((9-7)*100=200) + Flank(2*30=60) = 1760
            const int expectedTotal = 1760;

            // Act
            ScoreBreakdown victoryScore = calculator.Calculate(session, BattleOutcome.Victory);
            ScoreBreakdown defeatScore = calculator.Calculate(session, BattleOutcome.Defeat);

            DateTime t1 = new DateTime(2026, 11, 20, 10, 0, 0, DateTimeKind.Utc);
            DateTime t2 = new DateTime(2026, 11, 20, 12, 0, 0, DateTimeKind.Utc);
            highScoreService.SubmitScore(new HighScoreEntry("SlowTie", "level_03", 1760, turnsUsed: 8, survivingUnits: 4, t1));
            highScoreService.SubmitScore(new HighScoreEntry("FastOld", "level_03", 1760, turnsUsed: 7, survivingUnits: 4, t1));
            highScoreService.SubmitScore(new HighScoreEntry("FastNew", "level_03", 1760, turnsUsed: 7, survivingUnits: 4, t2));
            IReadOnlyList<HighScoreEntry> ranking = highScoreService.GetTopScores();

            // Assert
            Assert.AreEqual(750, victoryScore.BaseClearScore);
            Assert.AreEqual(150, victoryScore.KillScore);
            Assert.AreEqual(600, victoryScore.SurvivalScore);
            Assert.AreEqual(200, victoryScore.ParTurnScore);
            Assert.AreEqual(60, victoryScore.FlankScore);
            Assert.AreEqual(expectedTotal, victoryScore.TotalScore);
            Assert.AreEqual(0, defeatScore.TotalScore);

            Assert.AreEqual("FastNew", ranking[0].PlayerName);
            Assert.AreEqual("FastOld", ranking[1].PlayerName);
            Assert.AreEqual("SlowTie", ranking[2].PlayerName);
        }
    }
}
