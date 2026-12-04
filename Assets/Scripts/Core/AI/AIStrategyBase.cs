using System;
using System.Collections.Generic;
using HexStrategy.Core.Entities;
using HexStrategy.Core.Interfaces;
using HexStrategy.Core.Rules;

namespace HexStrategy.Core.AI
{
    public abstract class AIStrategyBase : IAIStrategy
    {
        protected readonly RuleEngine _ruleEngine;
        protected readonly IPathfinder _pathfinder;

        protected AIStrategyBase(RuleEngine ruleEngine, IPathfinder pathfinder)
        {
            _ruleEngine = ruleEngine ?? throw new ArgumentNullException(nameof(ruleEngine));
            _pathfinder = pathfinder ?? throw new ArgumentNullException(nameof(pathfinder));
        }

        protected DifficultyConfig GetDifficulty(BattleSession session)
        {
            return _ruleEngine.Balance.GetDifficultyConfig(session.Difficulty);
        }

        public AIAction DecideAction(BattleSession session, Unit actingUnit)
        {
            if (session == null || actingUnit == null || !actingUnit.IsAlive || actingUnit.HasActed)
            {
                HexCoord safePos = actingUnit != null ? actingUnit.Position : default;
                return AIAction.CreateWait(safePos, new[] { safePos }, 0f);
            }

            Faction opposingFaction = actingUnit.Faction == Faction.Enemy ? Faction.Player : Faction.Enemy;
            IReadOnlyList<Unit> enemyTargets = session.GetAliveUnits(opposingFaction);
            bool hasAliveDefenseObjective =
                session.ObjectiveType == ObjectiveType.Defense &&
                actingUnit.Faction == Faction.Enemy &&
                session.DefenseStructure != null &&
                session.DefenseStructure.IsAlive;
            if (enemyTargets.Count == 0 && !hasAliveDefenseObjective)
            {
                return AIAction.CreateWait(actingUnit.Position, new[] { actingUnit.Position }, 0f);
            }

            IReadOnlyList<Unit> allies = session.GetAliveUnits(actingUnit.Faction);
            HexGrid grid = session.Grid;

            var sortedEnemies = new List<Unit>(enemyTargets);
            sortedEnemies.Sort((a, b) => string.Compare(a.Id, b.Id, StringComparison.Ordinal));

            IReadOnlyDictionary<HexCoord, int> reachableMap = actingUnit.HasMoved
                ? new Dictionary<HexCoord, int>()
                : _pathfinder.GetReachableTiles(grid, actingUnit);
            var candidatePositions = new List<HexCoord>(reachableMap.Count + 1) { actingUnit.Position };

            var sortedReachable = new List<HexCoord>(reachableMap.Keys);
            sortedReachable.Sort(CompareCoords);
            for (int i = 0; i < sortedReachable.Count; i++)
            {
                candidatePositions.Add(sortedReachable[i]);
            }

            bool hasBest = false;
            AIAction bestAction = default;
            float bestScore = float.NegativeInfinity;

            for (int p = 0; p < candidatePositions.Count; p++)
            {
                HexCoord pos = candidatePositions[p];
                HexTile tile = grid.GetTile(pos);
                int effectiveMaxRange = actingUnit.GetEffectiveMaxRange(tile.TerrainType);
                float posScore = ScorePosition(session, actingUnit, pos, tile, sortedEnemies);

                // Branch 2.3a: Evaluate standard attacks against all opposing units in range
                int moveCostToPos = pos == actingUnit.Position
                    ? 0
                    : (reachableMap.TryGetValue(pos, out int cachedCost) ? cachedCost : 0);
                int simulatedRemainingMp = Math.Max(0, actingUnit.RemainingMovePoints - moveCostToPos);

                // Defense objective siege check: attack the stationary Keep / Citadel Gate!
                if (hasAliveDefenseObjective)
                {
                    DefenseStructure structure = session.DefenseStructure;
                    int distToKeep = pos.DistanceTo(structure.Position);
                    if (distToKeep >= actingUnit.MinRange && distToKeep <= effectiveMaxRange)
                    {
                        int structureDmg = _ruleEngine.CalculateStructureAttackDamage(
                            session,
                            actingUnit,
                            pos,
                            structure,
                            skillDamageMultiplier: 1.0f,
                            attackerRemainingMpOverride: simulatedRemainingMp);
                        float totalScore = posScore + ScoreDefenseStructureAttack(
                            session,
                            actingUnit,
                            pos,
                            structure,
                            structureDmg);

                        if (!hasBest || IsBetterAction(totalScore, AIActionType.Attack, structure.Position, pos, bestScore, bestAction))
                        {
                            IReadOnlyList<HexCoord> path = BuildMovePath(grid, actingUnit, pos);
                            bestAction = AIAction.CreateAttack(pos, path, structure.Position, totalScore);
                            bestScore = totalScore;
                            hasBest = true;
                        }
                    }
                }

                for (int t = 0; t < sortedEnemies.Count; t++)
                {
                    Unit target = sortedEnemies[t];
                    int dist = pos.DistanceTo(target.Position);
                    if (dist < actingUnit.MinRange || dist > effectiveMaxRange)
                    {
                        continue;
                    }

                    CombatPreview preview = _ruleEngine.CalculateAttackPreview(
                        session,
                        actingUnit,
                        pos,
                        target,
                        simulatedRemainingMp);
                    float totalScore = posScore + ScoreAttack(session, actingUnit, pos, target, preview);

                    if (!hasBest || IsBetterAction(totalScore, AIActionType.Attack, target.Position, pos, bestScore, bestAction))
                    {
                        IReadOnlyList<HexCoord> path = BuildMovePath(grid, actingUnit, pos);
                        bestAction = AIAction.CreateAttack(pos, path, target.Position, totalScore);
                        bestScore = totalScore;
                        hasBest = true;
                    }
                }

                // Branch 2.3b: Evaluate ready active skills
                float skillDifficultyBonus = GetDifficulty(session).AiSkillUsageBonus;
                for (int s = 0; s < actingUnit.Skills.Count; s++)
                {
                    ISkill skill = actingUnit.Skills[s];
                    if (!skill.IsReady)
                    {
                        continue;
                    }

                    List<HexCoord> skillTargets = CollectCandidateSkillTargets(
                        session,
                        actingUnit,
                        pos,
                        skill,
                        sortedEnemies,
                        allies);
                    skillTargets.Sort(CompareCoords);

                    for (int k = 0; k < skillTargets.Count; k++)
                    {
                        HexCoord targetCoord = skillTargets[k];
                        SkillPreview skillPreview = skill.PreviewEffect(session, actingUnit, pos, targetCoord);
                        float skillScore = ScoreSkill(session, actingUnit, pos, targetCoord, skillPreview);
                        if (skillScore <= 0f)
                        {
                            continue;
                        }

                        skillScore = Math.Max(1f, skillScore + skillDifficultyBonus);
                        float totalScore = posScore + skillScore;
                        if (!hasBest || IsBetterAction(totalScore, AIActionType.UseSkill, targetCoord, pos, bestScore, bestAction))
                        {
                            IReadOnlyList<HexCoord> path = BuildMovePath(grid, actingUnit, pos);
                            bestAction = AIAction.CreateSkill(pos, path, skill.SkillId, targetCoord, totalScore);
                            bestScore = totalScore;
                            hasBest = true;
                        }
                    }
                }
            }

            if (hasBest)
            {
                return bestAction;
            }

            return DecideFallbackMove(session, actingUnit, candidatePositions, sortedEnemies);
        }

        protected virtual float ScoreDefenseStructureAttack(
            BattleSession session,
            Unit unit,
            HexCoord pos,
            DefenseStructure structure,
            int expectedDamage)
        {
            float focus = Math.Max(0.65f, GetDifficulty(session).AiTacticalFocusMultiplier);
            float score = (145f + expectedDamage * 3.2f) * focus;
            if (expectedDamage >= structure.CurrentHp)
            {
                score += 650f;
            }

            return score;
        }

        protected HexCoord? FindBestDefenseStructureApproachGoal(
            BattleSession session,
            Unit unit,
            out int approachPathCost)
        {
            approachPathCost = int.MaxValue;
            if (session.ObjectiveType != ObjectiveType.Defense ||
                unit.Faction != Faction.Enemy ||
                session.DefenseStructure == null ||
                !session.DefenseStructure.IsAlive)
            {
                return null;
            }

            HexCoord structurePos = session.DefenseStructure.Position;
            int minRange = unit.MinRange;
            int maxRange = unit.MaxRange;
            HexCoord? bestCoord = null;
            int bestMetric = int.MaxValue;

            foreach (KeyValuePair<HexCoord, HexTile> kv in session.Grid.Tiles)
            {
                HexTile tile = kv.Value;
                if (!tile.CanStopOn() && !ReferenceEquals(tile.Occupant, unit))
                {
                    continue;
                }

                int distToKeep = kv.Key.DistanceTo(structurePos);
                if (distToKeep < minRange || distToKeep > maxRange)
                {
                    continue;
                }

                IReadOnlyList<HexCoord> path = _pathfinder.FindShortestPathFrom(
                    session.Grid,
                    unit,
                    unit.Position,
                    kv.Key,
                    ignoreMoveLimit: true);
                if (path.Count == 0)
                {
                    continue;
                }

                int pathCost = ComputePathMoveCost(session.Grid, path);
                int rangePreferencePenalty = !unit.CanMeleeCounter && distToKeep == 1 ? 2 : 0;
                int metric = pathCost + rangePreferencePenalty;

                if (metric < bestMetric ||
                    (metric == bestMetric && bestCoord.HasValue && CompareCoords(kv.Key, bestCoord.Value) < 0))
                {
                    bestMetric = metric;
                    approachPathCost = pathCost;
                    bestCoord = kv.Key;
                }
            }

            return bestCoord;
        }

        protected abstract float ScorePosition(
            BattleSession session,
            Unit unit,
            HexCoord pos,
            HexTile tile,
            IReadOnlyList<Unit> enemies);

        protected abstract float ScoreAttack(
            BattleSession session,
            Unit unit,
            HexCoord pos,
            Unit target,
            CombatPreview preview);

        protected abstract float ScoreSkill(
            BattleSession session,
            Unit unit,
            HexCoord pos,
            HexCoord targetCoord,
            SkillPreview skillPreview);

        protected abstract AIAction DecideFallbackMove(
            BattleSession session,
            Unit unit,
            IReadOnlyList<HexCoord> candidatePositions,
            IReadOnlyList<Unit> enemies);

        protected IReadOnlyList<HexCoord> BuildMovePath(HexGrid grid, Unit unit, HexCoord destination)
        {
            if (destination == unit.Position)
            {
                return new[] { unit.Position };
            }

            IReadOnlyList<HexCoord> path = _pathfinder.FindShortestPath(grid, unit, destination, ignoreMoveLimit: false);
            return path.Count > 0 ? path : new[] { unit.Position };
        }

        protected Unit ResolveAllyAtTarget(BattleSession session, Unit actingUnit, HexCoord castPos, HexCoord targetCoord)
        {
            if (targetCoord == castPos)
            {
                return actingUnit;
            }

            Unit occupant = session.Grid.GetTile(targetCoord).Occupant;
            if (occupant != null && occupant.IsAlive && occupant.Faction == actingUnit.Faction)
            {
                return occupant;
            }

            return null;
        }

        protected bool HasOpposingUnitInAttackRange(BattleSession session, Unit actingUnit, HexCoord pos)
        {
            Faction opposingFaction = actingUnit.Faction == Faction.Enemy ? Faction.Player : Faction.Enemy;
            IReadOnlyList<Unit> enemies = session.GetAliveUnits(opposingFaction);
            HexTile tile = session.Grid.GetTile(pos);
            int maxRange = actingUnit.GetEffectiveMaxRange(tile.TerrainType);
            for (int i = 0; i < enemies.Count; i++)
            {
                int dist = pos.DistanceTo(enemies[i].Position);
                if (dist >= actingUnit.MinRange && dist <= maxRange)
                {
                    return true;
                }
            }

            return false;
        }

        protected bool AnyEnemyCanReach(BattleSession session, Unit actingUnit, HexCoord pos)
        {
            Faction opposingFaction = actingUnit.Faction == Faction.Enemy ? Faction.Player : Faction.Enemy;
            IReadOnlyList<Unit> enemies = session.GetAliveUnits(opposingFaction);
            for (int i = 0; i < enemies.Count; i++)
            {
                Unit enemy = enemies[i];
                int maxReach = enemy.GetEffectiveMovePoints() + enemy.GetEffectiveMaxRange(TerrainType.Hill);
                if (enemy.Position.DistanceTo(pos) <= maxReach)
                {
                    return true;
                }
            }

            return false;
        }

        protected int ComputeMinPathCostToGoalOrAdjacent(
            HexGrid grid,
            Unit unit,
            HexCoord fromPos,
            HexCoord goalCoord,
            bool stepOntoGoalAllowed)
        {
            if (stepOntoGoalAllowed)
            {
                if (fromPos == goalCoord)
                {
                    return 0;
                }

                HexTile goalTile = grid.GetTile(goalCoord);
                if (goalTile.CanStopOn() || ReferenceEquals(goalTile.Occupant, unit))
                {
                    IReadOnlyList<HexCoord> directPath = _pathfinder.FindShortestPathFrom(
                        grid,
                        unit,
                        fromPos,
                        goalCoord,
                        ignoreMoveLimit: true);
                    if (directPath.Count > 0)
                    {
                        return ComputePathMoveCost(grid, directPath);
                    }
                }
            }

            if (fromPos.DistanceTo(goalCoord) == 1)
            {
                return 0;
            }

            int bestCost = int.MaxValue;
            IReadOnlyList<HexTile> neighbors = grid.GetNeighborTiles(goalCoord);
            for (int i = 0; i < neighbors.Count; i++)
            {
                HexTile adjTile = neighbors[i];
                if (!adjTile.CanStopOn() && !ReferenceEquals(adjTile.Occupant, unit))
                {
                    continue;
                }

                IReadOnlyList<HexCoord> path = _pathfinder.FindShortestPathFrom(
                    grid,
                    unit,
                    fromPos,
                    adjTile.Coord,
                    ignoreMoveLimit: true);
                if (path.Count > 0)
                {
                    int cost = ComputePathMoveCost(grid, path);
                    if (cost < bestCost)
                    {
                        bestCost = cost;
                    }
                }
            }

            return bestCost;
        }

        protected AIAction PickMoveReducingDistance(
            BattleSession session,
            Unit unit,
            IReadOnlyList<HexCoord> candidatePositions,
            HexCoord goalCoord,
            bool preferCover,
            bool stepOntoGoalAllowed = false)
        {
            HexCoord bestPos = unit.Position;
            float bestScore = float.NegativeInfinity;

            for (int i = 0; i < candidatePositions.Count; i++)
            {
                HexCoord pos = candidatePositions[i];
                int pathCost = ComputeMinPathCostToGoalOrAdjacent(
                    session.Grid,
                    unit,
                    pos,
                    goalCoord,
                    stepOntoGoalAllowed);
                HexTile tile = session.Grid.GetTile(pos);
                float coverBonus = (preferCover &&
                    (tile.TerrainType == TerrainType.Forest || tile.TerrainType == TerrainType.Hill))
                    ? 1.5f
                    : 0f;

                float score = pathCost < int.MaxValue
                    ? -pathCost * 10.0f + coverBonus
                    : -pos.DistanceTo(goalCoord) * 2.0f + coverBonus;

                if (score > bestScore + 1e-5f ||
                    (Math.Abs(score - bestScore) <= 1e-5f && CompareCoords(pos, bestPos) < 0))
                {
                    bestScore = score;
                    bestPos = pos;
                }
            }

            IReadOnlyList<HexCoord> path = BuildMovePath(session.Grid, unit, bestPos);
            return AIAction.CreateWait(bestPos, path, bestScore);
        }

        protected Unit FindNearestEnemy(BattleSession session, Unit unit, IReadOnlyList<Unit> enemies)
        {
            if (enemies == null || enemies.Count == 0)
            {
                return null;
            }

            Unit bestEnemy = enemies[0];
            int bestCost = int.MaxValue;
            int bestHexDist = int.MaxValue;

            for (int i = 0; i < enemies.Count; i++)
            {
                Unit candidate = enemies[i];
                int cost = ComputeMinPathCostToGoalOrAdjacent(
                    session.Grid,
                    unit,
                    unit.Position,
                    candidate.Position,
                    stepOntoGoalAllowed: false);
                int hexDist = unit.Position.DistanceTo(candidate.Position);

                if (cost < bestCost || (cost == bestCost && hexDist < bestHexDist))
                {
                    bestCost = cost;
                    bestHexDist = hexDist;
                    bestEnemy = candidate;
                }
            }

            return bestEnemy;
        }

        private static int ComputePathMoveCost(HexGrid grid, IReadOnlyList<HexCoord> path)
        {
            int total = 0;
            for (int i = 1; i < path.Count; i++)
            {
                total += grid.GetTile(path[i]).MoveCost;
            }

            return total;
        }

        private static List<HexCoord> CollectCandidateSkillTargets(
            BattleSession session,
            Unit actingUnit,
            HexCoord castPos,
            ISkill skill,
            IReadOnlyList<Unit> enemies,
            IReadOnlyList<Unit> allies)
        {
            var targets = new List<HexCoord>();
            switch (skill.SkillType)
            {
                case SkillType.Guard:
                case SkillType.AttackBuff:
                case SkillType.Whirlwind:
                case SkillType.SiegeQuake:
                    if (skill.CanExecuteFromPosition(session, actingUnit, castPos, castPos))
                    {
                        targets.Add(castPos);
                    }

                    break;

                case SkillType.RetreatShot:
                    for (int i = 0; i < enemies.Count; i++)
                    {
                        Unit enemy = enemies[i];
                        if (skill.CanExecuteFromPosition(session, actingUnit, castPos, enemy.Position))
                        {
                            targets.Add(enemy.Position);
                        }
                    }

                    break;

                case SkillType.Heal:
                    if (skill.CanExecuteFromPosition(session, actingUnit, castPos, castPos))
                    {
                        targets.Add(castPos);
                    }

                    for (int i = 0; i < allies.Count; i++)
                    {
                        Unit ally = allies[i];
                        if (ReferenceEquals(ally, actingUnit))
                        {
                            continue;
                        }

                        int dist = castPos.DistanceTo(ally.Position);
                        if (dist >= skill.MinRange &&
                            dist <= skill.MaxRange &&
                            skill.CanExecuteFromPosition(session, actingUnit, castPos, ally.Position))
                        {
                            targets.Add(ally.Position);
                        }
                    }

                    break;

                case SkillType.PiercingThrust:
                    for (int d = 0; d < HexCoord.Directions.Count; d++)
                    {
                        HexCoord rayTarget = castPos.Add(HexCoord.Directions[d]);
                        if (skill.CanExecuteFromPosition(session, actingUnit, castPos, rayTarget))
                        {
                            targets.Add(rayTarget);
                        }
                    }

                    break;
            }

            return targets;
        }

        private static bool IsBetterAction(
            float candidateScore,
            AIActionType candidateType,
            HexCoord candidateTarget,
            HexCoord candidatePos,
            float bestScore,
            AIAction bestAction)
        {
            const float epsilon = 1e-5f;
            if (candidateScore > bestScore + epsilon)
            {
                return true;
            }

            if (candidateScore < bestScore - epsilon)
            {
                return false;
            }

            // Deterministic tie-breaking: Attack > UseSkill > Wait -> targetCoord (R, Q) -> pos (R, Q)
            int candPriority = GetActionTypePriority(candidateType);
            int bestPriority = GetActionTypePriority(bestAction.ActionType);
            if (candPriority != bestPriority)
            {
                return candPriority > bestPriority;
            }

            if (bestAction.TargetCoord.HasValue)
            {
                int targetCmp = CompareCoords(candidateTarget, bestAction.TargetCoord.Value);
                if (targetCmp != 0)
                {
                    return targetCmp < 0;
                }
            }

            return CompareCoords(candidatePos, bestAction.MoveDestination) < 0;
        }

        private static int GetActionTypePriority(AIActionType actionType)
        {
            switch (actionType)
            {
                case AIActionType.Attack:
                    return 3;
                case AIActionType.UseSkill:
                    return 2;
                default:
                    return 1;
            }
        }

        protected static int CompareCoords(HexCoord a, HexCoord b)
        {
            int rCmp = a.R.CompareTo(b.R);
            return rCmp != 0 ? rCmp : a.Q.CompareTo(b.Q);
        }
    }
}
