using System;
using System.Collections.Generic;
using HexStrategy.Core.Entities;
using HexStrategy.Core.Exceptions;
using HexStrategy.Core.Interfaces;

namespace HexStrategy.Core.Rules
{
    public sealed class MoveValidator
    {
        private readonly IPathfinder _pathfinder;

        public MoveValidator(IPathfinder pathfinder)
        {
            _pathfinder = pathfinder ?? throw new ArgumentNullException(nameof(pathfinder));
        }

        public MovePreview EvaluateMove(BattleSession session, Unit unit, HexCoord destination)
        {
            if (session == null)
            {
                throw new InvalidMoveException("BattleSession cannot be null.");
            }

            if (unit == null)
            {
                throw new InvalidMoveException("Unit cannot be null.");
            }

            int maxMp = unit.GetEffectiveMovePoints();
            int remainingMp = unit.RemainingMovePoints;

            if (!session.Grid.IsInBounds(destination))
            {
                return new MovePreview(
                    destination,
                    TerrainType.Plain,
                    tileMoveCost: 1,
                    terrainDefenseBonus: 0,
                    terrainAttackMultiplier: 1.0f,
                    pathMoveCost: 0,
                    remainingMovePointsBefore: remainingMp,
                    maxMovePoints: maxMp,
                    remainingMovePointsAfter: remainingMp,
                    stepCount: 0,
                    blockReason: MoveBlockReason.OutOfBounds,
                    path: Array.Empty<HexCoord>());
            }

            HexTile destTile = session.Grid.GetTile(destination);

            if (destination == unit.Position)
            {
                return new MovePreview(
                    destination,
                    destTile.TerrainType,
                    destTile.MoveCost,
                    destTile.DefenseBonus,
                    destTile.AttackMultiplier,
                    pathMoveCost: 0,
                    remainingMovePointsBefore: remainingMp,
                    maxMovePoints: maxMp,
                    remainingMovePointsAfter: remainingMp,
                    stepCount: 0,
                    blockReason: MoveBlockReason.SameTile,
                    path: Array.Empty<HexCoord>());
            }

            if (!unit.IsAlive || unit.HasActed)
            {
                return new MovePreview(
                    destination,
                    destTile.TerrainType,
                    destTile.MoveCost,
                    destTile.DefenseBonus,
                    destTile.AttackMultiplier,
                    pathMoveCost: 0,
                    remainingMovePointsBefore: remainingMp,
                    maxMovePoints: maxMp,
                    remainingMovePointsAfter: remainingMp,
                    stepCount: 0,
                    blockReason: MoveBlockReason.AlreadyActed,
                    path: Array.Empty<HexCoord>());
            }

            if (!destTile.IsPassable)
            {
                return new MovePreview(
                    destination,
                    destTile.TerrainType,
                    destTile.MoveCost,
                    destTile.DefenseBonus,
                    destTile.AttackMultiplier,
                    pathMoveCost: 0,
                    remainingMovePointsBefore: remainingMp,
                    maxMovePoints: maxMp,
                    remainingMovePointsAfter: remainingMp,
                    stepCount: 0,
                    blockReason: MoveBlockReason.ImpassableTerrain,
                    path: Array.Empty<HexCoord>());
            }

            if (destTile.HasAliveDefenseStructure || destTile.Occupant != null)
            {
                return new MovePreview(
                    destination,
                    destTile.TerrainType,
                    destTile.MoveCost,
                    destTile.DefenseBonus,
                    destTile.AttackMultiplier,
                    pathMoveCost: 0,
                    remainingMovePointsBefore: remainingMp,
                    maxMovePoints: maxMp,
                    remainingMovePointsAfter: remainingMp,
                    stepCount: 0,
                    blockReason: MoveBlockReason.OccupiedTile,
                    path: Array.Empty<HexCoord>());
            }

            IReadOnlyDictionary<HexCoord, int> reachable = _pathfinder.GetReachableTiles(session.Grid, unit);
            if (reachable.TryGetValue(destination, out int reachableCost))
            {
                IReadOnlyList<HexCoord> shortestPath = _pathfinder.FindShortestPath(
                    session.Grid,
                    unit,
                    destination,
                    ignoreMoveLimit: false);
                if (shortestPath != null && shortestPath.Count >= 2)
                {
                    int remainingAfter = Math.Max(0, remainingMp - reachableCost);
                    return new MovePreview(
                        destination,
                        destTile.TerrainType,
                        destTile.MoveCost,
                        destTile.DefenseBonus,
                        destTile.AttackMultiplier,
                        pathMoveCost: reachableCost,
                        remainingMovePointsBefore: remainingMp,
                        maxMovePoints: maxMp,
                        remainingMovePointsAfter: remainingAfter,
                        stepCount: shortestPath.Count - 1,
                        blockReason: MoveBlockReason.None,
                        path: shortestPath);
                }
            }

            // Compute shortest unconstrained path to distinguish insufficient MP vs completely walled-off path
            IReadOnlyList<HexCoord> unlimitedPath = _pathfinder.FindShortestPath(
                session.Grid,
                unit,
                destination,
                ignoreMoveLimit: true);
            if (unlimitedPath == null || unlimitedPath.Count < 2)
            {
                return new MovePreview(
                    destination,
                    destTile.TerrainType,
                    destTile.MoveCost,
                    destTile.DefenseBonus,
                    destTile.AttackMultiplier,
                    pathMoveCost: 0,
                    remainingMovePointsBefore: remainingMp,
                    maxMovePoints: maxMp,
                    remainingMovePointsAfter: remainingMp,
                    stepCount: 0,
                    blockReason: MoveBlockReason.PathBlocked,
                    path: Array.Empty<HexCoord>());
            }

            int requiredMp = 0;
            for (int i = 1; i < unlimitedPath.Count; i++)
            {
                requiredMp += session.Grid.GetTile(unlimitedPath[i]).MoveCost;
            }

            MoveBlockReason mpReason = remainingMp <= 0
                ? MoveBlockReason.OutOfMovePoints
                : MoveBlockReason.InsufficientMovePoints;

            return new MovePreview(
                destination,
                destTile.TerrainType,
                destTile.MoveCost,
                destTile.DefenseBonus,
                destTile.AttackMultiplier,
                pathMoveCost: requiredMp,
                remainingMovePointsBefore: remainingMp,
                maxMovePoints: maxMp,
                remainingMovePointsAfter: remainingMp,
                stepCount: unlimitedPath.Count - 1,
                blockReason: mpReason,
                path: Array.Empty<HexCoord>());
        }

        public void ValidateMove(BattleSession session, Unit unit, HexCoord destination)
        {
            ValidateActiveTurnAndUnit(session, unit);

            MovePreview preview = EvaluateMove(session, unit, destination);
            if (preview.CanMove)
            {
                return;
            }

            switch (preview.BlockReason)
            {
                case MoveBlockReason.OutOfBounds:
                    throw new InvalidMoveException($"Move destination {destination} is outside grid bounds.");

                case MoveBlockReason.SameTile:
                    throw new InvalidMoveException($"Unit '{unit.Id}' is already standing on {destination}.");

                case MoveBlockReason.AlreadyActed:
                    throw new InvalidMoveException($"Unit '{unit.Id}' has already acted this turn.");

                case MoveBlockReason.ImpassableTerrain:
                    throw new InvalidMoveException(
                        $"Destination {destination} is impassable ({preview.TerrainType}) and unreachable for unit '{unit.Id}'.");

                case MoveBlockReason.OccupiedTile:
                    throw new InvalidMoveException(
                        $"Destination {destination} is occupied and unreachable for unit '{unit.Id}'.");

                case MoveBlockReason.OutOfMovePoints:
                    throw new InvalidMoveException(
                        $"Unit '{unit.Id}' has 0 MovePoints remaining this turn (0/{preview.MaxMovePoints} MP) and cannot reach {destination}.");

                case MoveBlockReason.InsufficientMovePoints:
                    throw new InvalidMoveException(
                        $"Insufficient MovePoints for unit '{unit.Id}' to reach {destination} ({preview.TerrainType}): requires {preview.PathMoveCost} MP, remaining {preview.RemainingMovePointsBefore}/{preview.MaxMovePoints} MP.");

                case MoveBlockReason.PathBlocked:
                default:
                    throw new InvalidMoveException(
                        $"Destination {destination} is unreachable for unit '{unit.Id}' because the path is blocked.");
            }
        }

        public void ValidateAttack(BattleSession session, Unit attacker, Unit target)
        {
            ValidateActiveTurnAndUnit(session, attacker);

            if (attacker.HasActed)
            {
                throw new InvalidMoveException($"Unit '{attacker.Id}' has already acted this turn.");
            }

            if (target == null || !target.IsAlive)
            {
                throw new InvalidMoveException("Attack target must be a living unit.");
            }

            if (attacker.Faction == target.Faction)
            {
                throw new InvalidMoveException($"Unit '{attacker.Id}' cannot attack friendly unit '{target.Id}'.");
            }

            HexTile attackerTile = session.Grid.GetTile(attacker.Position);
            int distance = attacker.Position.DistanceTo(target.Position);
            int effectiveMaxRange = attacker.GetEffectiveMaxRange(attackerTile.TerrainType);

            if (distance < attacker.MinRange || distance > effectiveMaxRange)
            {
                throw new InvalidMoveException(
                    $"Target '{target.Id}' at distance {distance} is outside attack range [{attacker.MinRange}..{effectiveMaxRange}] of unit '{attacker.Id}'.");
            }
        }

        public void ValidateSkill(BattleSession session, Unit caster, string skillId, HexCoord targetCoord)
        {
            ValidateActiveTurnAndUnit(session, caster);

            if (caster.HasActed)
            {
                throw new InvalidMoveException($"Unit '{caster.Id}' has already acted this turn.");
            }

            ISkill skill = caster.GetSkillById(skillId);
            if (skill == null)
            {
                throw new InvalidMoveException($"Unit '{caster.Id}' does not possess skill '{skillId}'.");
            }

            if (skill.IsExhausted)
            {
                throw new InvalidMoveException(
                    $"Skill '{skillId}' on unit '{caster.Id}' has already been used ({skill.UsesUsed}/{skill.MaxUsesPerBattle} uses per battle).");
            }

            if (!skill.IsReady)
            {
                throw new InvalidMoveException(
                    $"Skill '{skillId}' on unit '{caster.Id}' is on cooldown ({skill.CurrentCooldown} turns remaining).");
            }

            if (!session.Grid.IsInBounds(targetCoord))
            {
                throw new InvalidMoveException($"Skill target coordinate {targetCoord} is outside grid bounds.");
            }

            if (!skill.CanExecute(session, caster, targetCoord))
            {
                throw new InvalidMoveException(
                    $"Unit '{caster.Id}' cannot cast skill '{skillId}' at {targetCoord}.");
            }
        }

        public void ValidatePlayerTacticalSkill(BattleSession session, string skillId, HexCoord targetCoord)
        {
            if (session == null)
            {
                throw new InvalidMoveException("BattleSession cannot be null.");
            }

            if (session.CurrentPhase != TurnPhase.PlayerPhase)
            {
                throw new InvalidMoveException(
                    $"Player tactical skills can only be cast during PlayerPhase, current phase is {session.CurrentPhase}.");
            }

            ISkill skill = session.GetPlayerTacticalSkillById(skillId);
            if (skill == null)
            {
                throw new InvalidMoveException($"Player tactical skill '{skillId}' is not available in this session.");
            }

            if (skill.IsExhausted)
            {
                throw new InvalidMoveException(
                    $"Tactical skill '{skillId}' has already been exhausted ({skill.UsesUsed}/{skill.MaxUsesPerBattle}).");
            }

            if (!skill.IsReady)
            {
                throw new InvalidMoveException(
                    $"Tactical skill '{skillId}' is on cooldown ({skill.CurrentCooldown} turns remaining).");
            }

            if (!session.Grid.IsInBounds(targetCoord))
            {
                throw new InvalidMoveException($"Tactical skill target coordinate {targetCoord} is outside grid bounds.");
            }

            if (!skill.CanExecute(session, null, targetCoord))
            {
                throw new InvalidMoveException(
                    $"Cannot cast tactical skill '{skillId}' at {targetCoord} (out of range or invalid terrain/target).");
            }
        }

        public void ValidateDeploymentReposition(BattleSession session, Unit unit, HexCoord destination)
        {
            if (session == null)
            {
                throw new InvalidMoveException("BattleSession cannot be null.");
            }

            if (session.CurrentPhase != TurnPhase.SquadPrep)
            {
                throw new InvalidMoveException(
                    $"Formation repositioning is only allowed during SquadPrep deployment phase, current phase is {session.CurrentPhase}.");
            }

            if (unit == null || !unit.IsAlive || unit.Faction != Faction.Player)
            {
                throw new InvalidMoveException("Only living player units can be repositioned during deployment.");
            }

            if (!session.Grid.IsInBounds(destination))
            {
                throw new InvalidMoveException($"Deployment destination {destination} is outside grid bounds.");
            }

            if (!session.Grid.IsInPlayerDeploymentZone(destination))
            {
                throw new InvalidMoveException(
                    $"Chỉ được phép xếp quân trong {HexGrid.MaxPlayerDeploymentDepth} hàng đầu của bản đồ (ô {destination} nằm ngoài vùng xuất quân).");
            }

            HexTile destTile = session.Grid.GetTile(destination);
            if (!destTile.IsPassable)
            {
                throw new InvalidMoveException(
                    $"Cannot deploy unit '{unit.Id}' onto impassable {destTile.TerrainType} tile {destination}.");
            }

            if (destTile.HasAliveDefenseStructure)
            {
                throw new InvalidMoveException(
                    $"Cannot deploy unit '{unit.Id}' onto defended structure tile {destination}.");
            }

            if (destTile.Occupant != null && destTile.Occupant.Faction != Faction.Player)
            {
                throw new InvalidMoveException(
                    $"Cannot deploy unit '{unit.Id}' onto enemy-occupied tile {destination}.");
            }
        }

        private static void ValidateActiveTurnAndUnit(BattleSession session, Unit unit)
        {
            if (session == null)
            {
                throw new InvalidMoveException("BattleSession cannot be null.");
            }

            if (session.CurrentPhase == TurnPhase.Victory || session.CurrentPhase == TurnPhase.Defeat)
            {
                throw new InvalidMoveException($"Battle has already ended ({session.CurrentPhase}).");
            }

            if (unit == null || !unit.IsAlive)
            {
                throw new InvalidMoveException("Acting unit must be alive.");
            }

            bool isValidPhaseForUnit =
                (session.CurrentPhase == TurnPhase.PlayerPhase && unit.Faction == Faction.Player) ||
                (session.CurrentPhase == TurnPhase.EnemyPhase && unit.Faction == Faction.Enemy);

            if (!isValidPhaseForUnit)
            {
                throw new InvalidMoveException(
                    $"Unit '{unit.Id}' ({unit.Faction}) cannot act during {session.CurrentPhase}.");
            }
        }
    }
}
