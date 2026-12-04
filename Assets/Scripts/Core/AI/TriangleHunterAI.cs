using System;
using System.Collections.Generic;
using HexStrategy.Core.Entities;
using HexStrategy.Core.Interfaces;
using HexStrategy.Core.Rules;

namespace HexStrategy.Core.AI
{
    public sealed class TriangleHunterAI : AIStrategyBase
    {
        public TriangleHunterAI(RuleEngine ruleEngine, IPathfinder pathfinder)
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

            bool gainsRangeOnHill =
                unit.GetEffectiveMaxRange(TerrainType.Hill) > unit.GetEffectiveMaxRange(TerrainType.Plain);
            if (tile.TerrainType == TerrainType.Hill)
            {
                score += (gainsRangeOnHill ? 25.0f : 15.0f) * focus;
            }
            else if (tile.TerrainType == TerrainType.Forest)
            {
                score += 15.0f * focus;
            }

            if (!unit.CanMeleeCounter)
            {
                int adjacentEnemies = 0;
                for (int i = 0; i < enemies.Count; i++)
                {
                    if (pos.DistanceTo(enemies[i].Position) == 1)
                    {
                        adjacentEnemies++;
                    }
                }

                score -= adjacentEnemies * 25.0f * focus;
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

            if (preview.TriangleRelation == TriangleRelation.Advantage)
            {
                score += 35.0f * focus;
            }
            else if (preview.TriangleRelation == TriangleRelation.Disadvantage)
            {
                score -= 30.0f * focus;
            }

            if (preview.IsFlanking)
            {
                score += 20.0f * focus;
            }

            if (preview.IsLethal)
            {
                score += 120.0f * focus;
            }

            score -= preview.ExpectedCounterDamage * 0.80f * focus;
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
                    return skillPreview.EstimatedDamage * 1.4f
                        + skillPreview.EstimatedHeal * 1.5f
                        + (skillPreview.AffectedTargetsCount >= 2 ? 40.0f : 5.0f);

                case SkillType.PiercingThrust:
                    return skillPreview.EstimatedDamage * 1.4f
                        + (skillPreview.AppliedMovePointsPenalty > 0 ? skillPreview.AffectedTargetsCount * 8.0f : 0.0f)
                        + (skillPreview.AffectedTargetsCount >= 2 ? 45.0f : 10.0f);

                case SkillType.SiegeQuake:
                    return skillPreview.EstimatedDamage * 1.4f + 30.0f;

                case SkillType.Heal:
                {
                    Unit ally = ResolveAllyAtTarget(session, unit, pos, targetCoord);
                    if (ally != null && ally.CurrentHp * 2 <= ally.MaxHp)
                    {
                        float missingRatio = 1.0f - (float)ally.CurrentHp / ally.MaxHp;
                        return 65.0f + missingRatio * 40.0f;
                    }

                    return -1.0f;
                }

                case SkillType.Guard:
                {
                    bool inDanger = AnyEnemyCanReach(session, unit, pos);
                    if (inDanger && !unit.IsDamageImmune() &&
                        (unit.CurrentHp * 100 <= unit.MaxHp * 75 || skillPreview.AffectedTargetsCount >= 2))
                    {
                        return 55.0f + (skillPreview.AffectedTargetsCount - 1) * 20.0f;
                    }

                    return -1.0f;
                }

                case SkillType.AttackBuff:
                    return (unit.GetTotalAttackMultiplier() <= 1.0f && HasOpposingUnitInAttackRange(session, unit, pos))
                        ? 110.0f
                        : -1.0f;

                case SkillType.RetreatShot:
                {
                    float disengageBonus = skillPreview.RetreatDistance > 0 ? 22.0f + skillPreview.RetreatDistance * 6.0f : 4.0f;
                    return skillPreview.EstimatedDamage * 1.45f + disengageBonus;
                }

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
            Unit bestTarget = enemies != null && enemies.Count > 0 ? enemies[0] : null;
            float bestTargetScore = float.NegativeInfinity;
            int bestTargetPathCost = int.MaxValue;

            if (enemies != null)
            {
                for (int i = 0; i < enemies.Count; i++)
                {
                    Unit candidate = enemies[i];
                    TriangleRelation relation = RuleEngine.GetTriangleRelation(unit.WeaponType, candidate.WeaponType);
                    float triPriority = 0f;
                    if (relation == TriangleRelation.Advantage)
                    {
                        triPriority = 35.0f;
                    }
                    else if (relation == TriangleRelation.Disadvantage)
                    {
                        triPriority = -25.0f;
                    }

                    int pathCost = ComputeMinPathCostToGoalOrAdjacent(
                        session.Grid,
                        unit,
                        unit.Position,
                        candidate.Position,
                        stepOntoGoalAllowed: false);
                    int effectiveDist = pathCost < int.MaxValue ? pathCost : unit.Position.DistanceTo(candidate.Position) * 3;
                    float score = triPriority - effectiveDist * 8.0f;

                    if (score > bestTargetScore)
                    {
                        bestTargetScore = score;
                        bestTarget = candidate;
                        bestTargetPathCost = pathCost;
                    }
                }
            }

            if (session.ObjectiveType == ObjectiveType.Defense &&
                session.DefenseStructure != null &&
                session.DefenseStructure.IsAlive)
            {
                HexCoord? approachTile = FindBestDefenseStructureApproachGoal(session, unit, out int distToApproach);
                if (approachTile.HasValue && distToApproach <= bestTargetPathCost + 3)
                {
                    return PickMoveReducingDistance(
                        session,
                        unit,
                        candidatePositions,
                        approachTile.Value,
                        preferCover: true,
                        stepOntoGoalAllowed: true);
                }

                if (bestTarget == null)
                {
                    return PickMoveReducingDistance(
                        session,
                        unit,
                        candidatePositions,
                        session.DefenseStructure.Position,
                        preferCover: true,
                        stepOntoGoalAllowed: false);
                }
            }

            if (bestTarget == null)
            {
                return AIAction.CreateWait(unit.Position, new[] { unit.Position }, 0f);
            }

            return PickMoveReducingDistance(
                session,
                unit,
                candidatePositions,
                bestTarget.Position,
                preferCover: true,
                stepOntoGoalAllowed: false);
        }
    }
}
