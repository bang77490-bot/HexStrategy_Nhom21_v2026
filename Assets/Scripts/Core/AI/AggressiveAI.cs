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
            if (session.ObjectiveType == ObjectiveType.Defense && session.Grid.DefensePoint.HasValue)
            {
                if (tile.IsDefensePoint)
                {
                    score += 500.0f;
                }
                else
                {
                    int distToDef = pos.DistanceTo(session.Grid.DefensePoint.Value);
                    score -= distToDef * 2.5f;
                }
            }

            if (tile.TerrainType == TerrainType.Hill)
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
                case SkillType.Whirlwind:
                    return skillPreview.EstimatedDamage * 1.45f
                        + skillPreview.EstimatedHeal * 1.2f
                        + (skillPreview.AffectedTargetsCount >= 2 ? 25.0f : 0.0f);

                case SkillType.PiercingThrust:
                    return skillPreview.EstimatedDamage * 1.45f
                        + (skillPreview.AppliedMovePointsPenalty > 0 ? skillPreview.AffectedTargetsCount * 6.0f : 0.0f)
                        + (skillPreview.AffectedTargetsCount >= 2 ? 30.0f : 0.0f);

                case SkillType.SiegeQuake:
                    return skillPreview.EstimatedDamage * 1.45f + 20.0f;

                case SkillType.Heal:
                    return (targetCoord == pos && unit.CurrentHp * 100 <= unit.MaxHp * 40) ? 55.0f : -1.0f;

                case SkillType.Guard:
                    return (AnyEnemyCanReach(session, unit, pos) && !unit.IsDamageImmune() &&
                            (unit.CurrentHp * 100 <= unit.MaxHp * 55 || skillPreview.AffectedTargetsCount >= 2))
                        ? 42.0f + (skillPreview.AffectedTargetsCount - 1) * 14.0f
                        : -1.0f;

                case SkillType.AttackBuff:
                    return (unit.GetTotalAttackMultiplier() <= 1.0f && HasOpposingUnitInAttackRange(session, unit, pos))
                        ? 105.0f
                        : -1.0f;

                case SkillType.RetreatShot:
                    return skillPreview.EstimatedDamage * 1.45f + (skillPreview.RetreatDistance > 0 ? 12.0f : 0.0f);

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

                if (distToDefPoint <= distToEnemy + 3)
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
