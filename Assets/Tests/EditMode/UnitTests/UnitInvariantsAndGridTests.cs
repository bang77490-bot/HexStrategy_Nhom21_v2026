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
    public sealed class UnitInvariantsAndGridTests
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
        public void UnitHpInvariants_ClampBetweenZeroAndMaxHp_AndRejectNegativeAmounts()
        {
            // Arrange
            Unit sword = _factory.CreateUnit("P1", Faction.Player, UnitClass.Sword, new HexCoord(0, 0));

            // Act & Assert — Negative values rejected
            Assert.Throws<InvalidMoveException>(() => sword.TakeDamage(-1));
            Assert.Throws<InvalidMoveException>(() => sword.Heal(-5));

            // Act — Overheal clamps to MaxHp (100)
            sword.TakeDamage(10);
            int healed = sword.Heal(50);

            // Assert
            Assert.AreEqual(10, healed);
            Assert.AreEqual(100, sword.CurrentHp);

            // Act — Overkill clamps to 0, dead unit cannot be healed
            sword.TakeDamage(999);
            int deadHeal = sword.Heal(25);

            // Assert
            Assert.AreEqual(0, sword.CurrentHp);
            Assert.IsFalse(sword.IsAlive);
            Assert.AreEqual(0, deadHeal);
            Assert.Throws<InvalidMoveException>(() => sword.MoveTo(new HexCoord(1, 0), 1));
        }

        [Test]
        public void MoveAndCooldownInvariants_PreventDoubleMoveMoveAfterActAndNegativeCooldown()
        {
            // Arrange
            Unit axe = _factory.CreateUnit("P1", Faction.Player, UnitClass.Axe, new HexCoord(1, 1));
            ISkill whirlwind = axe.GetSkillById("WhirlwindSkill");

            // Act — Spend 1 of 2 MovePoints
            axe.MoveTo(new HexCoord(2, 1), 1);
            whirlwind.TickCooldown(); // Already 0 -> must stay 0

            // Assert
            Assert.AreEqual(1, axe.RemainingMovePoints);
            Assert.IsTrue(axe.HasMoved);
            Assert.AreEqual(0, whirlwind.CurrentCooldown);
            Assert.Throws<InvalidMoveException>(() => axe.MoveTo(new HexCoord(3, 1), 1)); // Double move forbidden

            // Arrange fresh turn -> Act first, then attempt Move
            axe.TickTurnStart();
            axe.MarkActed();

            // Assert
            Assert.AreEqual(2, axe.RemainingMovePoints);
            Assert.Throws<InvalidMoveException>(() => axe.MoveTo(new HexCoord(3, 1), 1)); // Move after act forbidden
        }

        [Test]
        public void HexCoordAndGrid_EnforceCubeInvariantBoundsAndObstacleExclusion()
        {
            // Arrange
            var specials = new[] { new SpecialTileDefinition(new HexCoord(2, 1), TerrainType.Obstacle) };
            BattleSession session = TestDataBuilder.CreateEmptySession(_balance, width: 7, height: 5, specialTiles: specials);
            Unit sword = _factory.CreateUnit("P1", Faction.Player, UnitClass.Sword, new HexCoord(1, 1));
            Unit axe = _factory.CreateUnit("P2", Faction.Player, UnitClass.Axe, new HexCoord(1, 1));
            session.RegisterUnit(sword);

            HexCoord a = new HexCoord(0, 0);
            HexCoord b = new HexCoord(2, 1); // s = -3 -> (|2| + |1| + |3|)/2 = 3

            // Act
            int dist = a.DistanceTo(b);
            bool outOfBounds = session.Grid.IsInBounds(new HexCoord(7, 0));

            // Assert
            Assert.AreEqual(0, b.Q + b.R + b.S);
            Assert.AreEqual(3, dist);
            Assert.IsFalse(outOfBounds);
            Assert.Throws<InvalidMoveException>(() => session.Grid.GetTile(new HexCoord(7, 0)));
            Assert.Throws<InvalidMoveException>(() => session.Grid.PlaceUnit(axe, new HexCoord(2, 1))); // Obstacle
            Assert.Throws<InvalidMoveException>(() => session.Grid.PlaceUnit(axe, new HexCoord(1, 1))); // Occupied
        }

        [Test]
        public void ForbiddenPhases_RejectPlayerCommandsDuringEnemyVictoryAndDefeatPhases()
        {
            // Arrange
            BattleSession session = TestDataBuilder.CreateEmptySession(_balance);
            Unit player = _factory.CreateUnit("P1", Faction.Player, UnitClass.Sword, new HexCoord(1, 1));
            Unit enemy = _factory.CreateUnit("E1", Faction.Enemy, UnitClass.Axe, new HexCoord(5, 1), AIType.Aggressive);
            session.RegisterUnit(player);
            session.RegisterUnit(enemy);
            TurnManager turnManager = TestDataBuilder.CreateTurnManager(session, _balance);

            // Act & Assert — EnemyPhase
            session.SetPhase(TurnPhase.EnemyPhase);
            Assert.Throws<InvalidMoveException>(() => turnManager.ExecutePlayerMove("P1", new HexCoord(2, 1)));
            Assert.Throws<InvalidMoveException>(() => turnManager.EndPlayerTurn());
            Assert.Throws<InvalidMoveException>(() => session.CreateSnapshot(1, 0)); // Save forbidden in EnemyPhase

            // Act & Assert — Victory terminal phase
            session.SetPhase(TurnPhase.Victory);
            Assert.Throws<InvalidMoveException>(() => turnManager.ExecutePlayerWait("P1"));

            // Act & Assert — Defeat terminal phase
            session.SetPhase(TurnPhase.Defeat);
            Assert.Throws<InvalidMoveException>(() => turnManager.ExecutePlayerMove("P1", new HexCoord(2, 1)));
        }

        [Test]
        public void SquadSetupValidator_EnforcesFirstTwoDeploymentRowsAndRejectsInvalidSelections()
        {
            // Arrange
            LevelDefinition level = TestDataBuilder.CreateCustomLevel();
            var validator = new SquadSetupValidator();
            HexCoord row1Tile = HexCoord.FromOddR(0, 0); // col 0 (1st row/line) -> valid
            HexCoord row2Tile = HexCoord.FromOddR(1, 3); // col 1 (2nd row/line) -> valid
            HexCoord outsideRow3Tile = HexCoord.FromOddR(2, 3); // col 2 (3rd row/line) -> FORBIDDEN!

            // Act & Assert
            Assert.Throws<InvalidMoveException>(() => validator.ValidateSquad(level, System.Array.Empty<SquadSlotSelection>()));
            Assert.Throws<InvalidMoveException>(() => validator.ValidateSquad(level, new[]
            {
                new SquadSlotSelection(UnitClass.Sword, row1Tile),
                new SquadSlotSelection(UnitClass.Axe, row1Tile) // Duplicate spawn
            }));
            Assert.Throws<InvalidMoveException>(() => validator.ValidateSquad(level, new[]
            {
                new SquadSlotSelection(UnitClass.Boss, row1Tile) // Boss class forbidden for player
            }));
            Assert.Throws<InvalidMoveException>(() => validator.ValidateSquad(level, new[]
            {
                new SquadSlotSelection(UnitClass.Sword, outsideRow3Tile) // Outside first 2 rows/lines!
            }));

            // Valid custom squad placement anywhere inside first 2 rows passes cleanly
            Assert.DoesNotThrow(() => validator.ValidateSquad(level, new[]
            {
                new SquadSlotSelection(UnitClass.Sword, row1Tile),
                new SquadSlotSelection(UnitClass.Archer, row2Tile)
            }));
        }
    }
}
