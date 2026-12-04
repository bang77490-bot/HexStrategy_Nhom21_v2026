using System;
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
            float focus = GetDifficulty(session).AiTacticalFocusMultiplier;
            if (session.ObjectiveType == ObjectiveType.Defense &&
                session.DefenseStructure != null &&
                session.DefenseStructure.IsAlive)
            {
                int distToDef = pos.DistanceTo(session.DefenseStructure.Position);
                score -= distToDef * 2.5f * Math.Max(0.75f, focus);
            }

            if (tile.TerrainType == TerrainType.Hill)
            {
                score += 3.0f * focus;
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
            float focus = GetDifficulty(session).AiTacticalFocusMultiplier;
            float score = preview.ExpectedDamage * 1.5f;
            if (preview.IsLethal)
            {
                score += 100.0f * focus;
            }

            if (preview.IsFlanking)
            {
                score += 10.0f * focus;
            }

            score -= preview.ExpectedCounterDamage * 0.25f * focus;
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
            int distToEnemy = int.MaxValue;
            HexCoord focusGoal = unit.Position;
            bool stepOntoGoal = false;

            if (enemies != null && enemies.Count > 0)
            {
                Unit nearestEnemy = FindNearestEnemy(session, unit, enemies);
                focusGoal = nearestEnemy.Position;
                distToEnemy = ComputeMinPathCostToGoalOrAdjacent(
                    session.Grid,
                    unit,
                    unit.Position,
                    nearestEnemy.Position,
                    stepOntoGoalAllowed: false);
            }

            if (session.ObjectiveType == ObjectiveType.Defense &&
                session.DefenseStructure != null &&
                session.DefenseStructure.IsAlive)
            {
                HexCoord? approachTile = FindBestDefenseStructureApproachGoal(session, unit, out int distToApproach);
                if (approachTile.HasValue && distToApproach <= distToEnemy + 4)
                {
                    focusGoal = approachTile.Value;
                    stepOntoGoal = true;
                }
                else if (enemies == null || enemies.Count == 0)
                {
                    focusGoal = session.DefenseStructure.Position;
                    stepOntoGoal = false;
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
