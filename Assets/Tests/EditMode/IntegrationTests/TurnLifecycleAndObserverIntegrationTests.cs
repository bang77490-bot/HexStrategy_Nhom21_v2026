using System.Collections.Generic;
using HexStrategy.Core.Entities;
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
            enemyAxe.TakeDamage(90); // 110 -> 20 HP remaining (Sword deals 26 dmg -> lethal, no counter)
            session.RegisterUnit(playerSword);
            session.RegisterUnit(enemyAxe);

            TurnManager turnManager = TestDataBuilder.CreateTurnManager(session, _balance, _ruleEngine);
            var observer = new FakeGameObserver();
            turnManager.Subscribe(observer);

            // Hand calculation for Victory score on Round 1:
            // Base=500 + Kills(1*50=50) + Survivors(1*150=150) + ParSaved((6-1)*100=500) + Flank(0) + Collision(0) = 1200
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
            Assert.AreEqual(26, observer.DamagedEvents[0].Damage);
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

            turnManager.Subscribe(null); // Must safely no-op
            turnManager.Subscribe(observerDetachedEarly);
            turnManager.Subscribe(observerSelfUnsubscribing);
            turnManager.Subscribe(observerPermanent);

            // Act — Unsubscribe first observer before any action, then execute move & end turn (triggers round advance)
            turnManager.Unsubscribe(observerDetachedEarly);
            turnManager.Unsubscribe(null); // Must safely no-op

            Assert.DoesNotThrow(() =>
            {
                turnManager.StartBattle();
                turnManager.ExecutePlayerMove("P01", new HexCoord(2, 2));
                turnManager.EndPlayerTurn();
            });

            // Assert
            Assert.AreEqual(0, observerDetachedEarly.TotalEventCount);
            Assert.AreEqual(1, observerSelfUnsubscribing.TotalEventCount); // Received StartBattle, then safely detached itself
            Assert.AreEqual(4, observerPermanent.TotalEventCount); // Turn1 Player + Move + Turn1 Enemy + Turn2 Player
            Assert.AreEqual(2, session.CurrentRound);
            Assert.AreEqual(1, passiveAI.DecideCallCount);
        }

        [Test]
        public void CleanReplayIsolation_FreshSessionHasZeroCarryOverStateFromPreviousRun()
        {
            // Arrange — Run Session 1 and heavily mutate state
            LevelDefinition level = TestDataBuilder.CreateCustomLevel();
            var session1 = new BattleSession(level, _balance);
            Unit p1First = _factory.CreateUnit("P01", Faction.Player, UnitClass.Shield, new HexCoord(0, 1));
            Unit e1First = _factory.CreateUnit("E01", Faction.Enemy, UnitClass.Axe, new HexCoord(4, 1), AIType.Aggressive);
            session1.RegisterUnit(p1First);
            session1.RegisterUnit(e1First);

            p1First.TakeDamage(50);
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

            // Assert — Session 2 is 100% clean
            Assert.AreEqual(1, session2.CurrentRound);
            Assert.AreEqual(TurnPhase.PlayerPhase, session2.CurrentPhase);
            Assert.AreEqual(0, session2.Metrics.EnemyKills);
            Assert.AreEqual(0, session2.Metrics.FlankCount);
            Assert.AreEqual(140, p1Second.CurrentHp);
            Assert.AreEqual(0, p1Second.ActiveBuffs.Count);
            Assert.AreEqual(0, p1Second.GetSkillById("GuardSkill").CurrentCooldown);
        }

        [Test]
        public void CommandDrivenBossPhaseShift_ViaFakeInputProvider_TriggersOnBossPhaseChangedOnce()
        {
            // Arrange — Boss at 140/260 HP (Phase 1); Axe moves adjacent and attacks (30 - 11 = 19 dmg -> 121/260 HP <= 50% -> Phase 2!)
            BattleSession session = TestDataBuilder.CreateEmptySession(_balance, objectiveType: ObjectiveType.BossKill);
            Unit axe = _factory.CreateUnit("P01", Faction.Player, UnitClass.Axe, new HexCoord(1, 2));
            Unit shield = _factory.CreateUnit("P02", Faction.Player, UnitClass.Shield, new HexCoord(0, 2));
            Unit boss = _factory.CreateUnit("B01", Faction.Enemy, UnitClass.Boss, new HexCoord(3, 2), AIType.Boss);
            boss.TakeDamage(120); // 260 -> 140 HP (140 * 2 = 280 > 260 -> still Phase 1)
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

            // Act — Drain BattleCommands from IInputProvider into TurnManager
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

            // Assert — Boss took 30 - 11 = 19 dmg (140 -> 121 HP), crossed 50%, notified OnBossPhaseChanged once
            Assert.AreEqual(121, boss.CurrentHp);
            Assert.IsTrue(boss.IsEnragedPhase);
            Assert.AreEqual(1, observer.BossPhaseChangedIds.Count);
            Assert.AreEqual("B01", observer.BossPhaseChangedIds[0]);
            Assert.AreEqual(2, observer.DamagedEvents.Count); // Primary + Boss melee counter
        }
    }
}
