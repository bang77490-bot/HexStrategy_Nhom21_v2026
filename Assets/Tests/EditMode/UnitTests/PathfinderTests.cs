using System.Collections.Generic;
using HexStrategy.Core.Entities;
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
        public void DijkstraReachableTiles_RespectsTerrainCostsObstaclesAlliesAndEnemies()
        {
            // Arrange — Sword (MovePoints=3) at (1,2)
            // Forest at (2,2) costs 2; Obstacle at (1,1) blocks; Ally at (0,2) passable but not stoppable; Enemy at (1,3) blocks
            var specials = new[]
            {
                new SpecialTileDefinition(new HexCoord(2, 2), TerrainType.Forest),
                new SpecialTileDefinition(new HexCoord(1, 1), TerrainType.Obstacle)
            };
            BattleSession session = TestDataBuilder.CreateEmptySession(_balance, width: 7, height: 5, specialTiles: specials);
            Unit mover = _factory.CreateUnit("P1", Faction.Player, UnitClass.Sword, new HexCoord(1, 2));
            Unit ally = _factory.CreateUnit("P2", Faction.Player, UnitClass.Shield, new HexCoord(0, 2));
            Unit enemy = _factory.CreateUnit("E1", Faction.Enemy, UnitClass.Axe, new HexCoord(1, 3), AIType.Aggressive);
            session.RegisterUnit(mover);
            session.RegisterUnit(ally);
            session.RegisterUnit(enemy);

            // Act
            IReadOnlyDictionary<HexCoord, int> reachable = _pathfinder.GetReachableTiles(session.Grid, mover);

            // Assert — Hand-verified Dijkstra costs:
            Assert.IsTrue(reachable.ContainsKey(new HexCoord(2, 2)));
            Assert.AreEqual(2, reachable[new HexCoord(2, 2)]);       // Direct entry into Forest = 2 MP
            Assert.IsTrue(reachable.ContainsKey(new HexCoord(3, 2)));
            Assert.AreEqual(3, reachable[new HexCoord(3, 2)]);       // (1,2)->(2,2)[2]->(3,2)[1] = 3 MP
            Assert.IsFalse(reachable.ContainsKey(new HexCoord(1, 1))); // Obstacle blocked
            Assert.IsFalse(reachable.ContainsKey(new HexCoord(1, 3))); // Enemy tile blocked
            Assert.IsFalse(reachable.ContainsKey(new HexCoord(0, 2))); // Cannot stop on Ally tile
            Assert.IsTrue(reachable.ContainsKey(new HexCoord(-1, 2))); // CAN pass through Ally (0,2)[1] to (-1,2)[1] = 2 MP
            Assert.AreEqual(2, reachable[new HexCoord(-1, 2)]);
        }

        [Test]
        public void AStarShortestPath_AvoidsObstacleAndChoosesCheaperPlainDetourOverForest()
        {
            // Arrange — Start (0,2), Goal (2,2), Sword has MovePoints = 3
            // Center (1,2) is Obstacle; Top path via (1,1) Forest costs 2+1+1 = 4; Bottom Plain path (0,3)->(1,3)->(2,2) costs 1+1+1 = 3
            var specials = new[]
            {
                new SpecialTileDefinition(new HexCoord(1, 2), TerrainType.Obstacle),
                new SpecialTileDefinition(new HexCoord(1, 1), TerrainType.Forest)
            };
            BattleSession session = TestDataBuilder.CreateEmptySession(_balance, width: 7, height: 5, specialTiles: specials);
            Unit sword = _factory.CreateUnit("P1", Faction.Player, UnitClass.Sword, new HexCoord(0, 2));
            session.RegisterUnit(sword);

            // Act
            IReadOnlyList<HexCoord> path = _pathfinder.FindShortestPath(
                session.Grid,
                sword,
                new HexCoord(2, 2),
                ignoreMoveLimit: false);

            // Assert
            Assert.AreEqual(4, path.Count);
            Assert.AreEqual(new HexCoord(0, 2), path[0]);
            Assert.AreEqual(new HexCoord(0, 3), path[1]);
            Assert.AreEqual(new HexCoord(1, 3), path[2]);
            Assert.AreEqual(new HexCoord(2, 2), path[3]);
        }

        [Test]
        public void AStarShortestPath_ReturnsEmptyWhenCompletelyWalledOffOrExceedsMoveLimit()
        {
            // Arrange — Surround (2,2) on all 6 neighbors with Obstacles
            HexCoord center = new HexCoord(2, 2);
            IReadOnlyList<HexCoord> ring = center.GetNeighbors();
            var specials = new List<SpecialTileDefinition>();
            for (int i = 0; i < ring.Count; i++)
            {
                specials.Add(new SpecialTileDefinition(ring[i], TerrainType.Obstacle));
            }

            BattleSession session = TestDataBuilder.CreateEmptySession(_balance, width: 7, height: 5, specialTiles: specials);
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
