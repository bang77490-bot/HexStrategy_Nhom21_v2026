using System;
using System.Collections.Generic;
using HexStrategy.App.Bootstrap;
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
        public void BaseMovement_AppliesClassMovePointsAndTerrainCosts_AndBlocksPassageThroughObstaclesAlliesAndEnemies()
        {
            // Arrange — Heavy Shield (MovePoints=2) at (1,2)
            // Forest at (2,2) costs 2; Obstacle at (2,1) blocks; Ally at (0,2) blocks passage; Enemy at (1,3) blocks passage
            var specials = new[]
            {
                new SpecialTileDefinition(new HexCoord(2, 2), TerrainType.Forest),
                new SpecialTileDefinition(new HexCoord(2, 1), TerrainType.Obstacle)
            };
            BattleSession session = TestDataBuilder.CreateEmptySession(_balance, width: 11, height: 8, specialTiles: specials);
            Unit mover = _factory.CreateUnit("P1", Faction.Player, UnitClass.Shield, new HexCoord(1, 2));
            Unit ally = _factory.CreateUnit("P2", Faction.Player, UnitClass.Sword, new HexCoord(0, 2));
            Unit enemy = _factory.CreateUnit("E1", Faction.Enemy, UnitClass.Axe, new HexCoord(1, 3), AIType.Aggressive);
            session.RegisterUnit(mover);
            session.RegisterUnit(ally);
            session.RegisterUnit(enemy);

            // Act
            IReadOnlyDictionary<HexCoord, int> reachable = _pathfinder.GetReachableTiles(session.Grid, mover);

            // Assert — Hand-verified Dijkstra costs with 2 MP budget (Shield) and zero pass-through:
            Assert.AreEqual(2, mover.MovePoints);
            Assert.AreEqual(3, ally.MovePoints); // Mobile Sword has 3 MP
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
            // Place an Obstacle at (2,2): Axe (2 MP) MUST detour through (1,3) -> (2,3) (total 2 MP).
            var specials = new[]
            {
                new SpecialTileDefinition(new HexCoord(2, 2), TerrainType.Obstacle)
            };
            BattleSession session = TestDataBuilder.CreateEmptySession(_balance, width: 11, height: 8, specialTiles: specials);
            Unit axe = _factory.CreateUnit("P1", Faction.Player, UnitClass.Axe, new HexCoord(1, 2));
            session.RegisterUnit(axe);

            // Act
            IReadOnlyList<HexCoord> path = _pathfinder.FindShortestPath(
                session.Grid,
                axe,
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
            // Shortest real detour around (2,2) is 3 steps (3 MP > Axe's 2 MP).
            var specials = new[]
            {
                new SpecialTileDefinition(new HexCoord(2, 2), TerrainType.Obstacle)
            };
            BattleSession session = TestDataBuilder.CreateEmptySession(_balance, width: 11, height: 8, specialTiles: specials);
            Unit axe = _factory.CreateUnit("P1", Faction.Player, UnitClass.Axe, new HexCoord(1, 2));
            session.RegisterUnit(axe);
            var validator = new MoveValidator(_pathfinder);

            // Act — With heavy 2 MP: (3,2) is NOT reachable (detour costs 3 MP > 2 MP)
            IReadOnlyDictionary<HexCoord, int> baseReachable = _pathfinder.GetReachableTiles(session.Grid, axe);
            IReadOnlyList<HexCoord> basePath = _pathfinder.FindShortestPath(session.Grid, axe, new HexCoord(3, 2), ignoreMoveLimit: false);
            IReadOnlyList<HexCoord> unlimitedDetour = _pathfinder.FindShortestPath(session.Grid, axe, new HexCoord(3, 2), ignoreMoveLimit: true);

            // Assert — 2 MP cannot jump through Obstacle (2,2); real detour requires 3 steps (4 nodes)
            Assert.IsFalse(baseReachable.ContainsKey(new HexCoord(3, 2)));
            Assert.AreEqual(0, basePath.Count);
            Assert.Throws<InvalidMoveException>(() => validator.ValidateMove(session, axe, new HexCoord(3, 2)));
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

        [Test]
        public void TerrainMoveCosts_Differentiate3MpMobileVs2MpHeavyAcrossPlainForestAndHill()
        {
            // Arrange — Sword (3 MP) at (1,2), Shield (2 MP) at (1,4).
            // Hill at (3,2) requires Plain (2,2)=1 + Hill (3,2)=2 = 3 MP from (1,2).
            // Forest at (3,4) requires Plain (2,4)=1 + Forest (3,4)=2 = 3 MP from (1,4).
            // Adjacent Hill at (2,5) costs 2 MP directly from (1,4).
            var specials = new[]
            {
                new SpecialTileDefinition(new HexCoord(3, 2), TerrainType.Hill),
                new SpecialTileDefinition(new HexCoord(3, 4), TerrainType.Forest),
                new SpecialTileDefinition(new HexCoord(1, 5), TerrainType.Hill)
            };
            BattleSession session = TestDataBuilder.CreateEmptySession(_balance, width: 11, height: 8, specialTiles: specials);
            Unit sword = _factory.CreateUnit("P1", Faction.Player, UnitClass.Sword, new HexCoord(1, 2));
            Unit shield = _factory.CreateUnit("P2", Faction.Player, UnitClass.Shield, new HexCoord(1, 4));
            session.RegisterUnit(sword);
            session.RegisterUnit(shield);

            var validator = new MoveValidator(_pathfinder);

            // Act
            MovePreview swordToHill = validator.EvaluateMove(session, sword, new HexCoord(3, 2));
            MovePreview shieldToFarForest = validator.EvaluateMove(session, shield, new HexCoord(3, 4));
            MovePreview shieldToAdjacentHill = validator.EvaluateMove(session, shield, new HexCoord(1, 5));

            // Assert — Hand-verified MP math:
            // Sword (3 MP): Plain(1) + Hill(2) = 3 MP -> CanMove, 0/3 MP left
            Assert.IsTrue(swordToHill.CanMove);
            Assert.AreEqual(3, swordToHill.PathMoveCost);
            Assert.AreEqual(0, swordToHill.RemainingMovePointsAfter);
            Assert.AreEqual(2, swordToHill.StepCount);

            // Shield (2 MP): Plain(1) + Forest(2) = 3 MP > 2 MP -> InsufficientMovePoints (missing 1 MP)
            Assert.IsFalse(shieldToFarForest.CanMove);
            Assert.AreEqual(MoveBlockReason.InsufficientMovePoints, shieldToFarForest.BlockReason);
            Assert.AreEqual(3, shieldToFarForest.PathMoveCost);
            Assert.AreEqual(2, shieldToFarForest.RemainingMovePointsBefore);
            Assert.AreEqual(1, shieldToFarForest.MissingMovePoints);
            Assert.Throws<InvalidMoveException>(() => validator.ValidateMove(session, shield, new HexCoord(3, 4)));

            // Shield (2 MP): adjacent Hill(2) = 2 MP -> CanMove (no softlock on heavy terrain!)
            Assert.IsTrue(shieldToAdjacentHill.CanMove);
            Assert.AreEqual(2, shieldToAdjacentHill.PathMoveCost);
            Assert.AreEqual(0, shieldToAdjacentHill.RemainingMovePointsAfter);
        }

        [Test]
        public void MultiStepMovement_SpendsRemainingMpIncrementallyAndBlocksWhenInsufficientForForestOrHill()
        {
            // Arrange — Sword (3 MP) at (1,2). Plain at (2,2), Plain at (3,2), Forest at (4,2) [2 MP], Plain at (3,3) [1 MP].
            var specials = new[]
            {
                new SpecialTileDefinition(new HexCoord(4, 2), TerrainType.Forest)
            };
            BattleSession session = TestDataBuilder.CreateEmptySession(_balance, width: 11, height: 8, specialTiles: specials);
            Unit sword = _factory.CreateUnit("P1", Faction.Player, UnitClass.Sword, new HexCoord(1, 2));
            Unit enemy = _factory.CreateUnit("E1", Faction.Enemy, UnitClass.Axe, new HexCoord(8, 2), AIType.Aggressive);
            session.RegisterUnit(sword);
            session.RegisterUnit(enemy);

            TurnManager turnManager = TestDataBuilder.CreateTurnManager(session, _balance, _ruleEngine, _pathfinder);
            var validator = new MoveValidator(_pathfinder);

            // Act 1 — Step 1 Plain: (1,2) -> (2,2) spends 1 MP (2/3 MP left)
            turnManager.ExecutePlayerMove("P1", new HexCoord(2, 2));
            int mpAfterStep1 = sword.RemainingMovePoints;

            // Act 2 — Step 1 Plain: (2,2) -> (3,2) spends 1 MP (1/3 MP left)
            turnManager.ExecutePlayerMove("P1", new HexCoord(3, 2));
            int mpAfterStep2 = sword.RemainingMovePoints;

            // Act 3 — Evaluate entering adjacent Forest (4,2) [costs 2 MP] with only 1 MP left -> BLOCKED!
            MovePreview forestBlocked = validator.EvaluateMove(session, sword, new HexCoord(4, 2));

            // Act 4 — Spend final 1 MP stepping onto adjacent Plain (3,3) -> 0/3 MP left
            turnManager.ExecutePlayerMove("P1", new HexCoord(3, 3));
            int mpAfterStep3 = sword.RemainingMovePoints;
            MovePreview outOfMpPreview = validator.EvaluateMove(session, sword, new HexCoord(3, 2));

            // Assert
            Assert.AreEqual(2, mpAfterStep1);
            Assert.AreEqual(1, mpAfterStep2);
            Assert.IsFalse(forestBlocked.CanMove);
            Assert.AreEqual(MoveBlockReason.InsufficientMovePoints, forestBlocked.BlockReason);
            Assert.AreEqual(2, forestBlocked.PathMoveCost);
            Assert.AreEqual(1, forestBlocked.MissingMovePoints);
            Assert.Throws<InvalidMoveException>(() => turnManager.ExecutePlayerMove("P1", new HexCoord(4, 2)));

            Assert.AreEqual(0, mpAfterStep3);
            Assert.IsFalse(sword.CanMoveMore);
            Assert.IsFalse(outOfMpPreview.CanMove);
            Assert.AreEqual(MoveBlockReason.OutOfMovePoints, outOfMpPreview.BlockReason);
            Assert.Throws<InvalidMoveException>(() => turnManager.ExecutePlayerMove("P1", new HexCoord(3, 2)));
        }

        [Test]
        public void MoveValidator_EvaluateMove_ReportsExactBlockReasonsAndSanitizedVietnameseFeedback()
        {
            // Arrange — Sword (3 MP) at (1,2), Obstacle at (2,2), walled-off tile at (5,5)
            HexCoord walledCoord = new HexCoord(5, 5);
            IReadOnlyList<HexCoord> ring = walledCoord.GetNeighbors();
            var specials = new List<SpecialTileDefinition>
            {
                new SpecialTileDefinition(new HexCoord(2, 2), TerrainType.Obstacle),
                new SpecialTileDefinition(new HexCoord(4, 2), TerrainType.Hill)
            };
            for (int i = 0; i < ring.Count; i++)
            {
                specials.Add(new SpecialTileDefinition(ring[i], TerrainType.Obstacle));
            }

            BattleSession session = TestDataBuilder.CreateEmptySession(_balance, width: 11, height: 8, specialTiles: specials);
            Unit sword = _factory.CreateUnit("P1", Faction.Player, UnitClass.Sword, new HexCoord(1, 2));
            session.RegisterUnit(sword);
            var validator = new MoveValidator(_pathfinder);

            // Act
            MovePreview obstaclePreview = validator.EvaluateMove(session, sword, new HexCoord(2, 2));
            MovePreview walledPreview = validator.EvaluateMove(session, sword, walledCoord);
            MovePreview farHillPreview = validator.EvaluateMove(session, sword, new HexCoord(4, 2)); // detours around (2,2) -> > 3 MP

            string obstacleMsg = UserFacingErrorFormatter.FormatMoveBlockedReason(obstaclePreview);
            string walledMsg = UserFacingErrorFormatter.FormatMoveBlockedReason(walledPreview);
            string farHillMsg = UserFacingErrorFormatter.FormatMoveBlockedReason(farHillPreview);

            // Assert
            Assert.AreEqual(MoveBlockReason.ImpassableTerrain, obstaclePreview.BlockReason);
            Assert.AreEqual(MoveBlockReason.PathBlocked, walledPreview.BlockReason);
            Assert.AreEqual(MoveBlockReason.InsufficientMovePoints, farHillPreview.BlockReason);
            Assert.Greater(farHillPreview.PathMoveCost, 3);

            Assert.IsTrue(obstacleMsg.Contains("Obstacle", StringComparison.OrdinalIgnoreCase));
            Assert.IsTrue(walledMsg.Contains("chặn", StringComparison.OrdinalIgnoreCase));
            Assert.IsTrue(farHillMsg.Contains("Không đủ MP", StringComparison.Ordinal));
            Assert.IsFalse(farHillMsg.Contains("P1", StringComparison.Ordinal));
        }
    }
}
