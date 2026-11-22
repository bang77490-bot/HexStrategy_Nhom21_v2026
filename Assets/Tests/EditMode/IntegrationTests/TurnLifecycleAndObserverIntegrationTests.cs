using System.Collections.Generic;
using HexStrategy.Core.Entities;
using HexStrategy.Core.Exceptions;
using HexStrategy.Core.Interfaces;
using HexStrategy.Core.Patterns;
using HexStrategy.Core.Rules;
using HexStrategy.Tests.EditMode.Fakes;
using NUnit.Framework;

namespace HexStrategy.Tests.EditMode.IntegrationTests
{
    [TestFixture]
    public sealed class TurnLifecycleAndObserverIntegrationTests
    {
        private BalanceConfig _balance;
        private RuleEngine _ruleEngine;
        private UnitFactory _factory;

        [SetUp]
        public void SetUp()
        {
            _balance = TestDataBuilder.CreateStandardBalance();
            _ruleEngine = new RuleEngine(_balance);
            _factory = new UnitFactory(_balance, _ruleEngine);
        }

        [Test]
        public void FullTurnLifecycle_MoveAttackEnemyPhaseAndVictory_NotifiesObserversWithAccuratePayloads()
        {
            // Arrange — Player Sword (1,2) moves to (2,2) and attacks wounded Enemy Axe (3,2, 20 HP) -> instant lethal Victory!
            BattleSession session = TestDataBuilder.CreateEmptySession(
                _balance,
                parTurns: 6,
                maxTurnLimit: 10,
                baseClearScore: 500);
            Unit playerSword = _factory.CreateUnit("P01", Faction.Player, UnitClass.Sword, new HexCoord(1, 2));
            Unit enemyAxe = _factory.CreateUnit("E01", Faction.Enemy, UnitClass.Axe, new HexCoord(3, 2), AIType.Aggressive);
            enemyAxe.TakeDamage(95); // 115 -> 20 HP remaining (Sword moves 1 tile -> 2 MP left -> floor(23*1.25*1.16)-6 = 27 dmg -> lethal)
            session.RegisterUnit(playerSword);
            session.RegisterUnit(enemyAxe);

            TurnManager turnManager = TestDataBuilder.CreateTurnManager(session, _balance, _ruleEngine);
            var observer = new FakeGameObserver();
            turnManager.Subscribe(observer);

            // Hand calculation for Victory score on Round 1:
            // Base=500 + Kills(1*50=50) + Survivors(1*150=150) + ParSaved((6-1)*100=500) + Flank(0) = 1200
            const int expectedVictoryScore = 1200;

            // Act
            turnManager.StartBattle();
            turnManager.ExecutePlayerMove("P01", new HexCoord(2, 2));
            turnManager.ExecutePlayerAttack("P01", "E01");

            // Assert
            Assert.AreEqual(TurnPhase.Victory, session.CurrentPhase);
            Assert.AreEqual(1, observer.MovedEvents.Count);
            Assert.AreEqual("P01", observer.MovedEvents[0].UnitId);
            Assert.AreEqual(1, observer.DamagedEvents.Count);
            Assert.AreEqual(27, observer.DamagedEvents[0].Damage);
            Assert.IsFalse(observer.DamagedEvents[0].IsCounter);
            Assert.AreEqual(1, observer.DefeatedUnitIds.Count);
            Assert.AreEqual("E01", observer.DefeatedUnitIds[0]);
            Assert.AreEqual(1, observer.BattleEndedEvents.Count);
            Assert.AreEqual(BattleOutcome.Victory, observer.BattleEndedEvents[0].Outcome);
            Assert.AreEqual(expectedVictoryScore, observer.BattleEndedEvents[0].Breakdown.TotalScore);
        }

        [Test]
        public void UnsubscribingObserver_BeforeAndDuringCallback_CausesZeroNullReferenceAndZeroLeakedEvents()
        {
            // Arrange
            BattleSession session = TestDataBuilder.CreateEmptySession(_balance);
            Unit p1 = _factory.CreateUnit("P01", Faction.Player, UnitClass.Sword, new HexCoord(1, 2));
            Unit e1 = _factory.CreateUnit("E01", Faction.Enemy, UnitClass.Axe, new HexCoord(5, 2), AIType.Aggressive);
            session.RegisterUnit(p1);
            session.RegisterUnit(e1);

            var passiveAI = new FakeAIStrategy();
            var aiMap = new Dictionary<AIType, IAIStrategy>
            {
                [AIType.Aggressive] = passiveAI,
                [AIType.TriangleHunter] = passiveAI,
                [AIType.Boss] = passiveAI
            };
            TurnManager turnManager = TestDataBuilder.CreateTurnManager(session, _balance, _ruleEngine, aiOverride: aiMap);

            var observerDetachedEarly = new FakeGameObserver();
            var observerSelfUnsubscribing = new FakeGameObserver();
            var observerPermanent = new FakeGameObserver();

            observerSelfUnsubscribing.OnAnyCallbackInvoked = () => turnManager.Unsubscribe(observerSelfUnsubscribing);

            turnManager.Subscribe(null);
            turnManager.Subscribe(observerDetachedEarly);
            turnManager.Subscribe(observerSelfUnsubscribing);
            turnManager.Subscribe(observerPermanent);

            // Act
            turnManager.Unsubscribe(observerDetachedEarly);
            turnManager.Unsubscribe(null);

            Assert.DoesNotThrow(() =>
            {
                turnManager.StartBattle();
                turnManager.ExecutePlayerMove("P01", new HexCoord(2, 2));
                turnManager.EndPlayerTurn();
            });

            // Assert
            Assert.AreEqual(0, observerDetachedEarly.TotalEventCount);
            Assert.AreEqual(1, observerSelfUnsubscribing.TotalEventCount);
            Assert.AreEqual(4, observerPermanent.TotalEventCount);
            Assert.AreEqual(2, session.CurrentRound);
            Assert.AreEqual(1, passiveAI.DecideCallCount);
        }

        [Test]
        public void CleanReplayIsolation_FreshSessionHasZeroCarryOverStateFromPreviousRun()
        {
            // Arrange — Run Session 1 and heavily mutate state (including exhausting Skill 1 HealSkill!)
            LevelDefinition level = TestDataBuilder.CreateCustomLevel();
            var session1 = new BattleSession(level, _balance);
            Unit p1First = _factory.CreateUnit("P01", Faction.Player, UnitClass.Shield, new HexCoord(0, 1));
            Unit e1First = _factory.CreateUnit("E01", Faction.Enemy, UnitClass.Axe, new HexCoord(4, 1), AIType.Aggressive);
            session1.RegisterUnit(p1First);
            session1.RegisterUnit(e1First);

            p1First.TakeDamage(50);
            p1First.GetSkillById("HealSkill").Execute(session1, p1First, p1First.Position);
            p1First.GetSkillById("GuardSkill").Execute(session1, p1First, p1First.Position);
            session1.AdvanceRound();
            session1.Metrics.RecordKill();
            session1.Metrics.RecordFlank();

            // Act — Construct Session 2 cleanly (Replay)
            var session2 = new BattleSession(level, _balance);
            Unit p1Second = _factory.CreateUnit("P01", Faction.Player, UnitClass.Shield, new HexCoord(0, 1));
            Unit e1Second = _factory.CreateUnit("E01", Faction.Enemy, UnitClass.Axe, new HexCoord(4, 1), AIType.Aggressive);
            session2.RegisterUnit(p1Second);
            session2.RegisterUnit(e1Second);

            // Assert
            Assert.AreEqual(1, session2.CurrentRound);
            Assert.AreEqual(TurnPhase.PlayerPhase, session2.CurrentPhase);
            Assert.AreEqual(0, session2.Metrics.EnemyKills);
            Assert.AreEqual(0, session2.Metrics.FlankCount);
            Assert.AreEqual(135, p1Second.CurrentHp);
            Assert.AreEqual(0, p1Second.ActiveBuffs.Count);
            Assert.AreEqual(0, p1Second.GetSkillById("HealSkill").UsesUsed);
            Assert.AreEqual(1, p1Second.GetSkillById("HealSkill").RemainingUses);
            Assert.IsTrue(p1Second.GetSkillById("HealSkill").IsReady);
            Assert.AreEqual(0, p1Second.GetSkillById("GuardSkill").CurrentCooldown);
        }

        [Test]
        public void CommandDrivenBossPhaseShift_ViaFakeInputProvider_TriggersOnBossPhaseChangedOnce()
        {
            // Arrange — Boss (280 HP, Def 12) at 150/280 HP (Phase 1).
            // Axe (Atk 28, 2 MP) moves 1 Plain tile -> 1 MP left (+8%): floor(28 * 1.08) - 12 = 30 - 12 = 18 dmg -> 132/280 HP (<= 140 -> Phase 2!)
            BattleSession session = TestDataBuilder.CreateEmptySession(_balance, objectiveType: ObjectiveType.BossKill);
            Unit axe = _factory.CreateUnit("P01", Faction.Player, UnitClass.Axe, new HexCoord(1, 2));
            Unit shield = _factory.CreateUnit("P02", Faction.Player, UnitClass.Shield, new HexCoord(0, 2));
            Unit boss = _factory.CreateUnit("B01", Faction.Enemy, UnitClass.Boss, new HexCoord(3, 2), AIType.Boss);
            boss.TakeDamage(130); // 280 -> 150 HP (still Phase 1)
            session.RegisterUnit(axe);
            session.RegisterUnit(shield);
            session.RegisterUnit(boss);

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

            var input = new FakeInputProvider();
            input.Enqueue(BattleCommand.CreateMove("P01", new HexCoord(2, 2)));
            input.Enqueue(BattleCommand.CreateAttack("P01", "B01"));

            // Act
            while (input.HasPendingCommand())
            {
                BattleCommand cmd = input.PollNextCommand();
                if (cmd.CommandType == BattleCommandType.Move)
                {
                    turnManager.ExecutePlayerMove(cmd.ActorUnitId, cmd.TargetCoord.Value);
                }
                else if (cmd.CommandType == BattleCommandType.Attack)
                {
                    turnManager.ExecutePlayerAttack(cmd.ActorUnitId, cmd.TargetUnitId);
                }
            }

            // Assert — Boss took floor(28 * 1.08) - 12 = 18 dmg (150 -> 132 HP), crossed 50% (140), notified OnBossPhaseChanged once
            Assert.AreEqual(132, boss.CurrentHp);
            Assert.IsTrue(boss.IsEnragedPhase);
            Assert.AreEqual(1, observer.BossPhaseChangedIds.Count);
            Assert.AreEqual("B01", observer.BossPhaseChangedIds[0]);
            Assert.AreEqual(2, observer.DamagedEvents.Count);
        }

        [Test]
        public void SwordSkill2_ThroughTurnManager_AllowsImmediateSameTurnAttackAndClearsUnconsumedBuffOnEndTurn()
        {
            // Arrange — Two Player Swords:
            // P01 casts BladeFocusSkill and immediately attacks adjacent Enemy Axe (Atk 26 * 1.35 * 1.25 = 43.875 -> 43 - 6 = 37 dmg!)
            // P02 casts BladeFocusSkill and does NOT attack -> EndPlayerTurn clears P02's unconsumed buff!
            BattleSession session = TestDataBuilder.CreateEmptySession(_balance);
            Unit swordAttacker = _factory.CreateUnit("P01", Faction.Player, UnitClass.Sword, new HexCoord(2, 2));
            Unit swordUnused = _factory.CreateUnit("P02", Faction.Player, UnitClass.Sword, new HexCoord(0, 2));
            Unit enemyAxe = _factory.CreateUnit("E01", Faction.Enemy, UnitClass.Axe, new HexCoord(3, 2), AIType.Aggressive);
            session.RegisterUnit(swordAttacker);
            session.RegisterUnit(swordUnused);
            session.RegisterUnit(enemyAxe);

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

            // Hand calculation: Sword Atk 23 * 1.25 (Sword > Axe) * 1.24 (3 MP) * 1.35 (BladeFocus) = 48.1275 -> floor 48; 48 - Axe Def 6 = 42
            const int expectedBoostedAdvantageDmg = 42;

            // Act — P01 buffs, stays ready, immediately strikes E01 in the SAME turn; P02 buffs then turn ends
            turnManager.StartBattle();
            turnManager.ExecutePlayerSkill("P01", "BladeFocusSkill", swordAttacker.Position);
            bool p01HasActedRightAfterSkill = swordAttacker.HasActed;
            TurnPhase phaseRightAfterSkill = session.CurrentPhase;

            turnManager.ExecutePlayerAttack("P01", "E01");
            bool p01HasActedAfterAttack = swordAttacker.HasActed;
            int p01BuffCountAfterAttack = swordAttacker.ActiveBuffs.Count;

            turnManager.ExecutePlayerSkill("P02", "BladeFocusSkill", swordUnused.Position);
            int p02BuffCountBeforeEndTurn = swordUnused.ActiveBuffs.Count;
            turnManager.EndPlayerTurn(); // Must clear P02's unconsumed AttackBoost before EnemyPhase & Round 2!

            // Assert
            Assert.IsFalse(p01HasActedRightAfterSkill);
            Assert.AreEqual(TurnPhase.PlayerPhase, phaseRightAfterSkill);
            Assert.AreEqual(expectedBoostedAdvantageDmg, observer.DamagedEvents[0].Damage);
            Assert.AreEqual(115 - expectedBoostedAdvantageDmg, enemyAxe.CurrentHp);
            Assert.IsTrue(p01HasActedAfterAttack);
            Assert.AreEqual(0, p01BuffCountAfterAttack);

            Assert.AreEqual(1, p02BuffCountBeforeEndTurn);
            Assert.AreEqual(0, swordUnused.ActiveBuffs.Count);
            Assert.AreEqual(2, session.CurrentRound);
            Assert.AreEqual(2, swordAttacker.GetSkillById("BladeFocusSkill").CurrentCooldown); // CD 3 -> 2
        }

        [Test]
        public void MultiTargetSkillExecution_ThroughTurnManager_NotifiesEveryHitDefeatAndTriggersVictory()
        {
            // Arrange — Player Lance (2,3) casts PiercingThrustSkill East hitting 2 wounded enemies at (3,3) and (4,3)
            BattleSession session = TestDataBuilder.CreateEmptySession(_balance, parTurns: 8, maxTurnLimit: 14, baseClearScore: 500);
            Unit lance = _factory.CreateUnit("P01", Faction.Player, UnitClass.Lance, new HexCoord(2, 3));
            Unit enemy1 = _factory.CreateUnit("E01", Faction.Enemy, UnitClass.Sword, new HexCoord(3, 3), AIType.Aggressive);
            Unit enemy2 = _factory.CreateUnit("E02", Faction.Enemy, UnitClass.Archer, new HexCoord(4, 3), AIType.Aggressive);
            enemy1.TakeDamage(90); // 105 -> 15 HP (PiercingThrust deals 25 -> lethal)
            enemy2.TakeDamage(65); // 80 -> 15 HP (PiercingThrust deals 22 -> lethal)
            session.RegisterUnit(lance);
            session.RegisterUnit(enemy1);
            session.RegisterUnit(enemy2);

            TurnManager turnManager = TestDataBuilder.CreateTurnManager(session, _balance, _ruleEngine);
            var observer = new FakeGameObserver();
            turnManager.Subscribe(observer);

            // Act
            turnManager.StartBattle();
            turnManager.ExecutePlayerSkill("P01", "PiercingThrustSkill", new HexCoord(3, 3));

            // Assert
            Assert.AreEqual(TurnPhase.Victory, session.CurrentPhase);
            Assert.AreEqual(1, observer.SkillEvents.Count);
            Assert.AreEqual(SkillType.PiercingThrust, observer.SkillEvents[0].SkillType);
            Assert.AreEqual(2, observer.DamagedEvents.Count);
            Assert.AreEqual(2, observer.DefeatedUnitIds.Count);
            Assert.IsNull(session.Grid.GetTile(new HexCoord(3, 3)).Occupant);
            Assert.IsNull(session.Grid.GetTile(new HexCoord(4, 3)).Occupant);
            Assert.AreEqual(1, observer.BattleEndedEvents.Count);
            Assert.AreEqual(BattleOutcome.Victory, observer.BattleEndedEvents[0].Outcome);
        }

        [Test]
        public void DeploymentPhase_AllowsRepositionAndSwapInFirst2Rows_RejectsOutsideAndTransitionsCleanlyToBattle()
        {
            // Arrange — Start session in SquadPrep deployment phase
            BattleSession session = TestDataBuilder.CreateEmptySession(_balance, initialPhase: TurnPhase.SquadPrep);
            Unit p1 = _factory.CreateUnit("P01", Faction.Player, UnitClass.Sword, HexCoord.FromOddR(0, 2));
            Unit p2 = _factory.CreateUnit("P02", Faction.Player, UnitClass.Archer, HexCoord.FromOddR(1, 2));
            Unit e1 = _factory.CreateUnit("E01", Faction.Enemy, UnitClass.Axe, HexCoord.FromOddR(7, 2), AIType.Aggressive);
            session.RegisterUnit(p1);
            session.RegisterUnit(p2);
            session.RegisterUnit(e1);

            TurnManager turnManager = TestDataBuilder.CreateTurnManager(session, _balance, _ruleEngine);
            var observer = new FakeGameObserver();
            turnManager.Subscribe(observer);

            HexCoord validEmptyInRow2 = HexCoord.FromOddR(1, 5);
            HexCoord invalidRow3 = HexCoord.FromOddR(2, 2);

            // Act & Assert — Battle commands forbidden before ConfirmDeployment
            Assert.Throws<InvalidMoveException>(() => turnManager.ExecutePlayerMove("P01", HexCoord.FromOddR(2, 2)));
            Assert.Throws<InvalidMoveException>(() => turnManager.RepositionDeploymentUnit("P01", invalidRow3));
            Assert.AreEqual(HexCoord.FromOddR(0, 2), p1.Position);

            // Act — Reposition, swap, and confirm deployment
            turnManager.RepositionDeploymentUnit("P01", validEmptyInRow2);
            turnManager.RepositionDeploymentUnit("P01", p2.Position);
            turnManager.ConfirmDeployment();

            // Assert
            Assert.AreEqual(TurnPhase.PlayerPhase, session.CurrentPhase);
            Assert.AreEqual(HexCoord.FromOddR(1, 2), p1.Position);
            Assert.AreEqual(validEmptyInRow2, p2.Position);
            Assert.AreEqual(2, session.InitialSquadDeployment.Count);
            Assert.AreEqual(1, observer.TurnEvents.Count);
            Assert.AreEqual(TurnPhase.PlayerPhase, observer.TurnEvents[0].Phase);
        }

        [Test]
        public void PlayerTacticalSkills_ThroughCommandsAndTurnManager_DealAoEDamageTickCooldownsWithoutAlteringTerrain()
        {
            // Arrange — Forest at (4,2) with enemy Sword on it; Plain at (3,3) with enemy Axe adjacent at (4,3)
            var specials = new[]
            {
                new SpecialTileDefinition(new HexCoord(4, 2), TerrainType.Forest)
            };
            BattleSession session = TestDataBuilder.CreateEmptySession(_balance, specialTiles: specials);
            Unit p1 = _factory.CreateUnit("P01", Faction.Player, UnitClass.Sword, new HexCoord(1, 2));
            Unit eSword = _factory.CreateUnit("E01", Faction.Enemy, UnitClass.Sword, new HexCoord(4, 2), AIType.Aggressive);
            Unit eAxe = _factory.CreateUnit("E02", Faction.Enemy, UnitClass.Axe, new HexCoord(4, 3), AIType.Aggressive);
            session.RegisterUnit(p1);
            session.RegisterUnit(eSword);
            session.RegisterUnit(eAxe);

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

            // Hand calculations:
            // FireArrowVolley (base 21) at (4,2) hits E01 (Sword Def 8 + Forest 3 = 11 -> 10 dmg) & E02 (Axe Def 6 -> 15 dmg)
            // StoneBarrage (base 26) at (3,3) hits E01 (dist((3,3),(4,2)) = 1 -> 26 - 11 = 15 dmg) & E02 (dist((3,3),(4,3)) = 1 -> 26 - 6 = 20 dmg)
            // Total damage: E01 = 10 + 15 = 25 (105 - 25 = 80 HP left); E02 = 15 + 20 = 35 (115 - 35 = 80 HP left)
            const int expectedSwordRemainingHp = 80;
            const int expectedAxeRemainingHp = 80;

            var input = new FakeInputProvider();
            input.Enqueue(BattleCommand.CreateTacticalSkill("FireArrowVolleySkill", new HexCoord(4, 2)));
            input.Enqueue(BattleCommand.CreateTacticalSkill("StoneBarrageSkill", new HexCoord(3, 3)));
            input.Enqueue(BattleCommand.CreateEndTurn());

            // Act — Execute BOTH player tactical skills via BattleCommand pipeline
            turnManager.StartBattle();
            while (input.HasPendingCommand())
            {
                BattleCommand cmd = input.PollNextCommand();
                if (cmd.CommandType == BattleCommandType.UseTacticalSkill)
                {
                    turnManager.ExecutePlayerTacticalSkill(cmd.SkillId, cmd.TargetCoord.Value);
                }
                else if (cmd.CommandType == BattleCommandType.EndTurn)
                {
                    turnManager.EndPlayerTurn();
                }
            }

            // Assert — Both skills fired, dealt exact AoE damage, ticked cooldowns (4->3, 5->4), and altered ZERO terrain!
            Assert.AreEqual(2, observer.SkillEvents.Count);
            Assert.AreEqual(SkillType.FireArrowVolley, observer.SkillEvents[0].SkillType);
            Assert.AreEqual(SkillType.StoneBarrage, observer.SkillEvents[1].SkillType);
            Assert.AreEqual(4, observer.DamagedEvents.Count);
            Assert.AreEqual(expectedSwordRemainingHp, eSword.CurrentHp);
            Assert.AreEqual(expectedAxeRemainingHp, eAxe.CurrentHp);

            Assert.AreEqual(TerrainType.Forest, session.Grid.GetTile(new HexCoord(4, 2)).TerrainType);
            Assert.AreEqual(TerrainType.Plain, session.Grid.GetTile(new HexCoord(3, 3)).TerrainType);
            Assert.IsTrue(session.Grid.GetTile(new HexCoord(3, 3)).IsPassable);

            Assert.AreEqual(3, session.GetPlayerTacticalSkillById("FireArrowVolleySkill").CurrentCooldown);
            Assert.AreEqual(4, session.GetPlayerTacticalSkillById("StoneBarrageSkill").CurrentCooldown);
        }
    }
}
