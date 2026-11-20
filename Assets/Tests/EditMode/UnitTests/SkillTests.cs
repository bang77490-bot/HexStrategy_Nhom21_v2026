using HexStrategy.Core.Entities;
using HexStrategy.Core.Exceptions;
using HexStrategy.Core.Interfaces;
using HexStrategy.Core.Patterns;
using HexStrategy.Core.Rules;
using HexStrategy.Tests.EditMode.Fakes;
using NUnit.Framework;

namespace HexStrategy.Tests.EditMode.UnitTests
{
    [TestFixture]
    public sealed class SkillTests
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
        public void PushSkill_IntoOpenTile_Deals85PercentDamageWithoutCounterAndDisplacesTarget()
        {
            // Arrange
            BattleSession session = TestDataBuilder.CreateEmptySession(_balance);
            Unit axe = _factory.CreateUnit("P1", Faction.Player, UnitClass.Axe, new HexCoord(1, 2));
            Unit sword = _factory.CreateUnit("E1", Faction.Enemy, UnitClass.Sword, new HexCoord(2, 2), AIType.Aggressive);
            session.RegisterUnit(axe);
            session.RegisterUnit(sword);
            ISkill push = axe.GetSkillById("PushSkill");

            // Hand calculation:
            // Axe (30) vs Sword (Disadvantage 0.80) * Push (0.85) = 20.4 -> floor = 20; 20 - Sword Def 8 = 12
            // Destination = (2,2) + (1,0) = (3,2) is open Plain -> no collision, no counter
            const int expectedSkillDamage = 12;

            // Act
            SkillExecutionResult result = push.Execute(session, axe, sword.Position);

            // Assert
            Assert.AreEqual(expectedSkillDamage, result.SkillDamage);
            Assert.AreEqual(0, result.CollisionDamage);
            Assert.IsTrue(result.TargetDisplaced);
            Assert.AreEqual(new HexCoord(3, 2), sword.Position);
            Assert.AreSame(sword, session.Grid.GetTile(new HexCoord(3, 2)).Occupant);
            Assert.IsNull(session.Grid.GetTile(new HexCoord(2, 2)).Occupant);
            Assert.AreEqual(88, sword.CurrentHp); // 100 - 12
            Assert.AreEqual(110, axe.CurrentHp);  // No counterattack
            Assert.AreEqual(2, push.CurrentCooldown);
            Assert.AreEqual(0, session.Metrics.CollisionCount);
        }

        [Test]
        public void PushSkill_IntoObstacle_DealsCollisionDamageIgnoringDefenseAndRecordsMetric()
        {
            // Arrange
            var specials = new[] { new SpecialTileDefinition(new HexCoord(3, 2), TerrainType.Obstacle) };
            BattleSession session = TestDataBuilder.CreateEmptySession(_balance, specialTiles: specials);
            Unit axe = _factory.CreateUnit("P1", Faction.Player, UnitClass.Axe, new HexCoord(1, 2));
            Unit lance = _factory.CreateUnit("E1", Faction.Enemy, UnitClass.Lance, new HexCoord(2, 2), AIType.Aggressive);
            session.RegisterUnit(axe);
            session.RegisterUnit(lance);
            ISkill push = axe.GetSkillById("PushSkill");

            // Hand calculation:
            // Skill dmg: floor(30 * 0.85 * 1.25) - 9 = floor(31.875) - 9 = 31 - 9 = 22
            // Collision into Obstacle at (3,2): +8 ignoring Def -> total 30
            const int expectedSkillDamage = 22;
            const int expectedCollisionDamage = 8;

            // Act
            SkillPreview preview = push.PreviewEffect(session, axe, axe.Position, lance.Position);
            SkillExecutionResult result = push.Execute(session, axe, lance.Position);

            // Assert
            Assert.IsTrue(preview.CausesCollision);
            Assert.AreEqual(expectedSkillDamage + expectedCollisionDamage, preview.EstimatedDamage);
            Assert.AreEqual(expectedSkillDamage, result.SkillDamage);
            Assert.AreEqual(expectedCollisionDamage, result.CollisionDamage);
            Assert.IsFalse(result.TargetDisplaced);
            Assert.AreEqual(new HexCoord(2, 2), lance.Position);
            Assert.AreEqual(75, lance.CurrentHp); // 105 - 22 - 8
            Assert.AreEqual(1, session.Metrics.CollisionCount);
        }

        [Test]
        public void PushSkill_IntoMapEdgeWithGuardingTarget_ReducesCollisionDamageByGuardBuff()
        {
            // Arrange — Grid width 7, row 0 has col 0..6 -> q 0..6; target at (6,0) pushed east to (7,0) out of bounds
            BattleSession session = TestDataBuilder.CreateEmptySession(_balance, width: 7, height: 5);
            Unit lance = _factory.CreateUnit("P1", Faction.Player, UnitClass.Lance, new HexCoord(5, 0));
            Unit shield = _factory.CreateUnit("E1", Faction.Enemy, UnitClass.Shield, new HexCoord(6, 0), AIType.Aggressive);
            shield.ApplyBuff(new StatusBuff(BuffType.Guarding, 0.40f, 1));
            session.RegisterUnit(lance);
            session.RegisterUnit(shield);
            ISkill push = lance.GetSkillById("PushSkill");

            // Hand calculation:
            // Skill dmg: floor(27 * 0.85 * 1.00) - 14 = floor(22.95) - 14 = 22 - 14 = 8; Guard 40% -> floor(8 * 0.60) = 4
            // Collision dmg (8) with Guard 40% -> floor(8 * 0.60) = floor(4.8) = 4
            const int expectedSkillDamage = 4;
            const int expectedCollisionDamage = 4;

            // Act
            SkillExecutionResult result = push.Execute(session, lance, shield.Position);

            // Assert
            Assert.AreEqual(expectedSkillDamage, result.SkillDamage);
            Assert.AreEqual(expectedCollisionDamage, result.CollisionDamage);
            Assert.IsFalse(result.TargetDisplaced);
            Assert.AreEqual(new HexCoord(6, 0), shield.Position);
            Assert.AreEqual(132, shield.CurrentHp); // 140 - 4 - 4
            Assert.AreEqual(1, session.Metrics.CollisionCount);
        }

        [Test]
        public void GuardSkill_Applies40PercentReductionAndExpiresOnNextOwnerTurnStart()
        {
            // Arrange
            BattleSession session = TestDataBuilder.CreateEmptySession(_balance);
            Unit shield = _factory.CreateUnit("P1", Faction.Player, UnitClass.Shield, new HexCoord(1, 2));
            Unit enemyAxe = _factory.CreateUnit("E1", Faction.Enemy, UnitClass.Axe, new HexCoord(2, 2), AIType.Aggressive);
            session.RegisterUnit(shield);
            session.RegisterUnit(enemyAxe);
            ISkill guard = shield.GetSkillById("GuardSkill");

            // Hand calculation:
            // Axe (30) vs Shield (Def 14): Raw = 30 - 14 = 16; with Guard 40% -> floor(16 * 0.60) = floor(9.6) = 9
            const int expectedGuardedDamage = 9;

            // Act
            guard.Execute(session, shield, shield.Position);
            CombatResolution attackWhileGuarding = _ruleEngine.ResolveAttack(session, enemyAxe, shield);
            shield.TickTurnStart();

            // Assert
            Assert.AreEqual(expectedGuardedDamage, attackWhileGuarding.PrimaryDamage);
            Assert.AreEqual(131, shield.CurrentHp); // 140 - 9
            Assert.AreEqual(0f, shield.GetTotalDamageReduction(), 1e-5f);
            Assert.AreEqual(0, shield.ActiveBuffs.Count);
            Assert.AreEqual(1, guard.CurrentCooldown); // 2 -> 1 after one TickTurnStart
        }

        [Test]
        public void HealSkill_Restores25HpAndClampsAtMaxHp_RejectsFullHpAndEnemies()
        {
            // Arrange
            BattleSession session = TestDataBuilder.CreateEmptySession(_balance);
            Unit sword = _factory.CreateUnit("P1", Faction.Player, UnitClass.Sword, new HexCoord(1, 2));
            Unit woundedAlly = _factory.CreateUnit("P2", Faction.Player, UnitClass.Axe, new HexCoord(2, 2));
            Unit enemy = _factory.CreateUnit("E1", Faction.Enemy, UnitClass.Axe, new HexCoord(1, 3), AIType.Aggressive);
            session.RegisterUnit(sword);
            session.RegisterUnit(woundedAlly);
            session.RegisterUnit(enemy);

            woundedAlly.TakeDamage(15); // 110 -> 95 HP (overheal clamp case: +25 must clamp to 110, actual heal = 15)
            enemy.TakeDamage(30);
            ISkill heal = sword.GetSkillById("HealSkill");

            // Act
            bool canHealFullSelf = heal.CanExecute(session, sword, sword.Position);
            bool canHealEnemy = heal.CanExecute(session, sword, enemy.Position);
            SkillExecutionResult result = heal.Execute(session, sword, woundedAlly.Position);

            // Assert
            Assert.IsFalse(canHealFullSelf);
            Assert.IsFalse(canHealEnemy);
            Assert.AreEqual(15, result.HealAmount);
            Assert.AreEqual(110, woundedAlly.CurrentHp);
            Assert.AreEqual(3, heal.CurrentCooldown);
            Assert.Throws<InvalidMoveException>(() => heal.Execute(session, sword, woundedAlly.Position));
        }
    }
}
