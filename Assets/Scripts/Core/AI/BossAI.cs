using System.Collections.Generic;
using HexStrategy.Core.Entities;
using HexStrategy.Core.Interfaces;
using HexStrategy.Core.Rules;

namespace HexStrategy.Core.AI
{
    public sealed class BossAI : AIStrategyBase
    {
        public BossAI(RuleEngine ruleEngine, IPathfinder pathfinder)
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
            bool isPhase2 = IsPhase2(unit);
            float focus = GetDifficulty(session).AiTacticalFocusMultiplier;
            float score = 0f;

            if (isPhase2)
            {
                if (tile.TerrainType == TerrainType.Forest)
                {
                    score += 25.0f * focus;
                }
                else if (tile.TerrainType == TerrainType.Hill)
                {
                    score += 20.0f * focus;
                }
            }
            else if (tile.TerrainType == TerrainType.Hill)
            {
                score += 10.0f * focus;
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
            bool isPhase2 = IsPhase2(unit);
            float focus = GetDifficulty(session).AiTacticalFocusMultiplier;
            float score = preview.ExpectedDamage * 1.5f;

            if (preview.IsFlanking)
            {
                score += 20.0f * focus;
            }

            if (!isPhase2)
            {
                if (preview.IsLethal)
                {
                    score += 110.0f * focus;
                }

                score -= preview.ExpectedCounterDamage * 0.35f * focus;
            }
            else
            {
                if (preview.IsLethal)
                {
                    score += 160.0f * focus;
                }

                float missingRatio = 1.0f - (float)target.CurrentHp / target.MaxHp;
                score += missingRatio * 45.0f * focus;

                if (!target.CanMeleeCounter)
                {
                    score += 35.0f * focus;
                }

                score -= preview.ExpectedCounterDamage * 0.70f * focus;
            }

            return score;
        }

        protected override float ScoreSkill(
            BattleSession session,
            Unit unit,
            HexCoord pos,
            HexCoord targetCoord,
            SkillPreview skillPreview)
        {
            bool isPhase2 = IsPhase2(unit);

            switch (skillPreview.SkillType)
            {
                case SkillType.Heal:
                    if (isPhase2 && targetCoord == pos && unit.CurrentHp * 100 <= unit.MaxHp * 45)
                    {
                        return 150.0f;
                    }

                    return -1.0f;

                case SkillType.SiegeQuake:
                {
                    if (isPhase2 && unit.GetTotalDamageReduction() <= 0f)
                    {
                        return 140.0f + skillPreview.EstimatedDamage * 1.3f;
                    }

                    if (skillPreview.AffectedTargetsCount >= 2)
                    {
                        return skillPreview.EstimatedDamage * 1.5f + 45.0f;
                    }

                    if (!isPhase2 && skillPreview.AffectedTargetsCount >= 1)
                    {
                        return skillPreview.EstimatedDamage * 1.4f + 15.0f;
                    }

                    return -1.0f;
                }

                case SkillType.Guard:
                    if (isPhase2 && unit.GetTotalDamageReduction() <= 0f)
                    {
                        return 140.0f;
                    }

                    return -1.0f;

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
            if (IsPhase2(unit))
            {
                Unit bestTarget = enemies[0];
                float bestScore = float.NegativeInfinity;

                for (int i = 0; i < enemies.Count; i++)
                {
                    Unit candidate = enemies[i];
                    float rangedBonus = !candidate.CanMeleeCounter ? 30.0f : 0.0f;
                    float missingRatio = 1.0f - (float)candidate.CurrentHp / candidate.MaxHp;
                    int pathCost = ComputeMinPathCostToGoalOrAdjacent(
                        session.Grid,
                        unit,
                        unit.Position,
                        candidate.Position,
                        stepOntoGoalAllowed: false);
                    int effectiveDist = pathCost < int.MaxValue
                        ? pathCost
                        : unit.Position.DistanceTo(candidate.Position) * 3;
                    float score = rangedBonus + missingRatio * 40.0f - effectiveDist * 10.0f;

                    if (score > bestScore)
                    {
                        bestScore = score;
                        bestTarget = candidate;
                    }
                }

                return PickMoveReducingDistance(
                    session,
                    unit,
                    candidatePositions,
                    bestTarget.Position,
                    preferCover: true,
                    stepOntoGoalAllowed: false);
            }

            Unit nearest = FindNearestEnemy(session, unit, enemies);
            return PickMoveReducingDistance(
                session,
                unit,
                candidatePositions,
                nearest.Position,
                preferCover: false,
                stepOntoGoalAllowed: false);
        }

        private static bool IsPhase2(Unit unit)
        {
            return unit.IsEnragedPhase || (unit.CurrentHp * 2 <= unit.MaxHp);
        }
    }
}
