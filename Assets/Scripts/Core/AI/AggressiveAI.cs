using System.Collections.Generic;
using HexStrategy.Core.Entities;
using HexStrategy.Core.Interfaces;
using HexStrategy.Core.Rules;

namespace HexStrategy.Core.AI
{
    public sealed class AggressiveAI : AIStrategyBase
    {
        public AggressiveAI(RuleEngine ruleEngine, IPathfinder pathfinder)
            : base(ruleEngine, pathfinder)
        {
        }

        protected override float ScorePosition(
            BattleSession session,
            Unit unit,
            HexCoord pos,
            HexTile tile,
            IReadOnlyList<Unit> enemies)
        {
            float score = 0f;
            if (tile.IsDefensePoint && session.ObjectiveType == ObjectiveType.Defense)
            {
                score += 40.0f;
            }
            else if (tile.TerrainType == TerrainType.Hill)
            {
                score += 3.0f;
            }

            return score;
        }

        protected override float ScoreAttack(
            BattleSession session,
            Unit unit,
            HexCoord pos,
            Unit target,
            CombatPreview preview)
        {
            float score = preview.ExpectedDamage * 1.5f;
            if (preview.IsLethal)
            {
                score += 100.0f;
            }

            if (preview.IsFlanking)
            {
                score += 10.0f;
            }

            score -= preview.ExpectedCounterDamage * 0.25f;
            return score;
        }

        protected override float ScoreSkill(
            BattleSession session,
            Unit unit,
            HexCoord pos,
            HexCoord targetCoord,
            SkillPreview skillPreview)
        {
            switch (skillPreview.SkillType)
            {
                case SkillType.Push:
                    return skillPreview.EstimatedDamage * 1.4f + (skillPreview.CausesCollision ? 25.0f : 0.0f);

                case SkillType.Heal:
                    return (targetCoord == pos && unit.CurrentHp * 100 < unit.MaxHp * 35) ? 50.0f : -1.0f;

                case SkillType.Guard:
                    return unit.CurrentHp * 100 < unit.MaxHp * 40 ? 35.0f : -1.0f;

                default:
                    return -1.0f;
            }
        }

        protected override AIAction DecideFallbackMove(
            BattleSession session,
            Unit unit,
            IReadOnlyList<HexCoord> candidatePositions,
            IReadOnlyList<Unit> enemies)
        {
            Unit nearestEnemy = FindNearestEnemy(session, unit, enemies);
            HexCoord focusGoal = nearestEnemy.Position;
            bool stepOntoGoal = false;

            if (session.ObjectiveType == ObjectiveType.Defense && session.Grid.DefensePoint.HasValue)
            {
                HexCoord defensePoint = session.Grid.DefensePoint.Value;
                int distToEnemy = ComputeMinPathCostToGoalOrAdjacent(
                    session.Grid,
                    unit,
                    unit.Position,
                    nearestEnemy.Position,
                    stepOntoGoalAllowed: false);
                int distToDefPoint = ComputeMinPathCostToGoalOrAdjacent(
                    session.Grid,
                    unit,
                    unit.Position,
                    defensePoint,
                    stepOntoGoalAllowed: true);

                if (distToDefPoint <= distToEnemy)
                {
                    focusGoal = defensePoint;
                    stepOntoGoal = true;
                }
            }

            return PickMoveReducingDistance(
                session,
                unit,
                candidatePositions,
                focusGoal,
                preferCover: false,
                stepOntoGoalAllowed: stepOntoGoal);
        }
    }
}
