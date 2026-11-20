using System.Collections.Generic;
using HexStrategy.Core.Entities;
using HexStrategy.Core.Exceptions;
using HexStrategy.Core.Patterns;
using HexStrategy.Core.Rules;
using HexStrategy.Tests.EditMode.Fakes;
using NUnit.Framework;

namespace HexStrategy.Tests.EditMode.UnitTests
{
    [TestFixture]
    public sealed class PathfinderTests
    {
        private BalanceConfig _balance;
        private RuleEngine _ruleEngine;
        private UnitFactory _factory;
        private Pathfinder _pathfinder;

        [SetUp]
        public void SetUp()
        {
            _balance = TestDataBuilder.CreateStandardBalance();
            _ruleEngine = new RuleEngine(_balance);
            _factory = new UnitFactory(_balance, _ruleEngine);
            _pathfinder = new Pathfinder();
        }

        [Test]
        public void BaseMovement_IsStandardizedAt2Tiles_AndBlocksPassageThroughObstaclesAlliesAndEnemies()
        {
            // Arrange — Sword (MovePoints=2) at (1,2)
            // Forest at (2,2) costs 2; Obstacle at (2,1) blocks; Ally at (0,2) blocks passage; Enemy at (1,3) blocks passage
            var specials = new[]
            {
                new SpecialTileDefinition(new HexCoord(2, 2), TerrainType.Forest),
                new SpecialTileDefinition(new HexCoord(2, 1), TerrainType.Obstacle)
            };
            BattleSession session = TestDataBuilder.CreateEmptySession(_balance, width: 11, height: 8, specialTiles: specials);
            Unit mover = _factory.CreateUnit("P1", Faction.Player, UnitClass.Sword, new HexCoord(1, 2));
            Unit ally = _factory.CreateUnit("P2", Faction.Player, UnitClass.Shield, new HexCoord(0, 2));
            Unit enemy = _factory.CreateUnit("E1", Faction.Enemy, UnitClass.Axe, new HexCoord(1, 3), AIType.Aggressive);
            session.RegisterUnit(mover);
            session.RegisterUnit(ally);
            session.RegisterUnit(enemy);

            // Act
            IReadOnlyDictionary<HexCoord, int> reachable = _pathfinder.GetReachableTiles(session.Grid, mover);

            // Assert — Hand-verified Dijkstra costs with 2 MP budget and zero pass-through:
            Assert.AreEqual(2, mover.MovePoints);
            Assert.IsTrue(reachable.ContainsKey(new HexCoord(2, 2)));
            Assert.AreEqual(2, reachable[new HexCoord(2, 2)]);          // Forest directly costs 2 MP
            Assert.IsFalse(reachable.ContainsKey(new HexCoord(3, 2)));  // Beyond 2 MP (Forest 2 + Plain 1 = 3 > 2)
            Assert.IsFalse(reachable.ContainsKey(new HexCoord(2, 1)));  // Obstacle blocked
            Assert.IsFalse(reachable.ContainsKey(new HexCoord(1, 3)));  // Enemy tile blocked
            Assert.IsFalse(reachable.ContainsKey(new HexCoord(0, 2)));  // Ally tile blocked
            Assert.IsFalse(reachable.ContainsKey(new HexCoord(-1, 2))); // Cannot pass through Ally (0,2) to reach (-1,2) in 2 MP!
            Assert.IsTrue(reachable.ContainsKey(new HexCoord(0, 3)));   // Open SW Plain = 1 MP
            Assert.AreEqual(1, reachable[new HexCoord(0, 3)]);
            Assert.IsTrue(reachable.ContainsKey(new HexCoord(-1, 3)));  // Detour via (0,3) -> (-1,3) = 2 MP
            Assert.AreEqual(2, reachable[new HexCoord(-1, 3)]);
        }

        [Test]
        public void DetourPath_RoutesAroundBlockingObstacleOrUnitWithin2MovePoints()
        {
            // Arrange — Start (1,2), Goal (2,3) at hex distance 2.
            // Two length-2 routes exist: via (2,2) or via (1,3).
            // Place an Obstacle at (2,2): path MUST detour through (1,3) -> (2,3) (total 2 MP).
            var specials = new[]
            {
                new SpecialTileDefinition(new HexCoord(2, 2), TerrainType.Obstacle)
            };
            BattleSession session = TestDataBuilder.CreateEmptySession(_balance, width: 11, height: 8, specialTiles: specials);
            Unit sword = _factory.CreateUnit("P1", Faction.Player, UnitClass.Sword, new HexCoord(1, 2));
            session.RegisterUnit(sword);

            // Act
            IReadOnlyList<HexCoord> path = _pathfinder.FindShortestPath(
                session.Grid,
                sword,
                new HexCoord(2, 3),
                ignoreMoveLimit: false);

            // Assert — Exact 2-step detour avoiding Obstacle (2,2): (1,2) -> (1,3) -> (2,3)
            Assert.AreEqual(3, path.Count);
            Assert.AreEqual(new HexCoord(1, 2), path[0]);
            Assert.AreEqual(new HexCoord(1, 3), path[1]);
            Assert.AreEqual(new HexCoord(2, 3), path[2]);
        }

        [Test]
        public void DetourPath_RoutesAroundBlockingAllyUnitWithin2MovePoints_WithoutPassingThroughUnit()
        {
            // Arrange — Start (1,2), Goal (2,3) at hex distance 2.
            // Blocking Ally stands at (2,2). Unit cannot pass through ally and must detour via (1,3) -> (2,3).
            BattleSession session = TestDataBuilder.CreateEmptySession(_balance, width: 11, height: 8);
            Unit mover = _factory.CreateUnit("P1", Faction.Player, UnitClass.Lance, new HexCoord(1, 2));
            Unit blockingAlly = _factory.CreateUnit("P2", Faction.Player, UnitClass.Shield, new HexCoord(2, 2));
            session.RegisterUnit(mover);
            session.RegisterUnit(blockingAlly);

            // Act
            IReadOnlyList<HexCoord> path = _pathfinder.FindShortestPath(
                session.Grid,
                mover,
                new HexCoord(2, 3),
                ignoreMoveLimit: false);

            // Assert — Must detour through (1,3) and never step through blockingAlly at (2,2)
            Assert.AreEqual(3, path.Count);
            Assert.AreEqual(new HexCoord(1, 2), path[0]);
            Assert.AreEqual(new HexCoord(1, 3), path[1]);
            Assert.AreEqual(new HexCoord(2, 3), path[2]);
            CollectionAssert.DoesNotContain(path, new HexCoord(2, 2));
        }

        [Test]
        public void StraightLineBlockedByObstacle_Requires3StepDetour_BlockedAt2MpAndReachableWhenIgnoringLimit()
        {
            // Arrange — Start (1,2), Goal (3,2) is at straight-line hex distance 2.
            // Middle tile (2,2) is blocked by an Obstacle.
            // Shortest real detour around (2,2) is 3 steps (3 MP > 2 MP).
            var specials = new[]
            {
                new SpecialTileDefinition(new HexCoord(2, 2), TerrainType.Obstacle)
            };
            BattleSession session = TestDataBuilder.CreateEmptySession(_balance, width: 11, height: 8, specialTiles: specials);
            Unit archer = _factory.CreateUnit("P1", Faction.Player, UnitClass.Archer, new HexCoord(1, 2));
            session.RegisterUnit(archer);
            var validator = new MoveValidator(_pathfinder);

            // Act — With base 2 MP: (3,2) is NOT reachable (detour costs 3 MP > 2 MP)
            IReadOnlyDictionary<HexCoord, int> baseReachable = _pathfinder.GetReachableTiles(session.Grid, archer);
            IReadOnlyList<HexCoord> basePath = _pathfinder.FindShortestPath(session.Grid, archer, new HexCoord(3, 2), ignoreMoveLimit: false);
            IReadOnlyList<HexCoord> unlimitedDetour = _pathfinder.FindShortestPath(session.Grid, archer, new HexCoord(3, 2), ignoreMoveLimit: true);

            // Assert — Base 2 MP cannot jump through Obstacle (2,2); real detour requires 3 steps (4 nodes)
            Assert.IsFalse(baseReachable.ContainsKey(new HexCoord(3, 2)));
            Assert.AreEqual(0, basePath.Count);
            Assert.Throws<InvalidMoveException>(() => validator.ValidateMove(session, archer, new HexCoord(3, 2)));
            Assert.AreEqual(4, unlimitedDetour.Count);
            Assert.AreEqual(new HexCoord(1, 2), unlimitedDetour[0]);
            Assert.AreEqual(new HexCoord(3, 2), unlimitedDetour[3]);
            CollectionAssert.DoesNotContain(unlimitedDetour, new HexCoord(2, 2));
        }

        [Test]
        public void AStarShortestPath_ReturnsEmptyWhenCompletelyWalledOffOrExceedsMoveLimit()
        {
            // Arrange — Surround (3,3) on all 6 neighbors with Obstacles
            HexCoord center = new HexCoord(3, 3);
            IReadOnlyList<HexCoord> ring = center.GetNeighbors();
            var specials = new List<SpecialTileDefinition>();
            for (int i = 0; i < ring.Count; i++)
            {
                specials.Add(new SpecialTileDefinition(ring[i], TerrainType.Obstacle));
            }

            BattleSession session = TestDataBuilder.CreateEmptySession(_balance, width: 11, height: 8, specialTiles: specials);
            Unit shield = _factory.CreateUnit("P1", Faction.Player, UnitClass.Shield, new HexCoord(0, 0)); // MovePoints = 2
            session.RegisterUnit(shield);

            // Act
            IReadOnlyList<HexCoord> blockedPath = _pathfinder.FindShortestPath(session.Grid, shield, center, ignoreMoveLimit: true);
            IReadOnlyList<HexCoord> overBudgetPath = _pathfinder.FindShortestPath(session.Grid, shield, new HexCoord(4, 0), ignoreMoveLimit: false);
            IReadOnlyList<HexCoord> ignoreLimitPath = _pathfinder.FindShortestPath(session.Grid, shield, new HexCoord(4, 0), ignoreMoveLimit: true);

            // Assert
            Assert.AreEqual(0, blockedPath.Count);
            Assert.AreEqual(0, overBudgetPath.Count);
            Assert.AreEqual(5, ignoreLimitPath.Count); // (0,0)->(1,0)->(2,0)->(3,0)->(4,0)
        }
    }
}
