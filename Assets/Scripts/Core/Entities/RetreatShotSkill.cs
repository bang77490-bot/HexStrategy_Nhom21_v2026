using System;
using System.Collections.Generic;
using HexStrategy.Core.Exceptions;
using HexStrategy.Core.Rules;

namespace HexStrategy.Core.Entities
{
    /// <summary>
    /// ArcherUnit Skill 2 (Bắn Nhảy Lùi / Retreat Shot):
    /// Attacks an enemy target within range (no counterattack), then jumps backward up to 2 hexes
    /// along the direction opposite to Archer -> Target. Stops immediately at the last valid tile
    /// before hitting an Obstacle, map boundary, or occupied tile.
    /// </summary>
    public sealed class RetreatShotSkill : SkillBase
    {
        private readonly float _damageMultiplier;
        private readonly int _retreatDistance;
        private readonly RuleEngine _ruleEngine;

        public RetreatShotSkill(
            string skillId,
            int maxCooldown,
            int minRange,
            int maxRange,
            float damageMultiplier,
            int retreatDistance,
            RuleEngine ruleEngine,
            int maxUsesPerBattle = 0)
            : base(skillId, SkillType.RetreatShot, maxCooldown, minRange, maxRange, maxUsesPerBattle)
        {
            if (damageMultiplier <= 0f)
            {
                throw new InvalidLevelDataException(
                    $"RetreatShotSkill '{skillId}' damageMultiplier must be > 0, got {damageMultiplier}.");
            }

            if (retreatDistance < 1)
            {
                throw new InvalidLevelDataException(
                    $"RetreatShotSkill '{skillId}' retreatDistance must be >= 1, got {retreatDistance}.");
            }

            _damageMultiplier = damageMultiplier;
            _retreatDistance = retreatDistance;
            _ruleEngine = ruleEngine ?? throw new ArgumentNullException(nameof(ruleEngine));
        }

        public int RetreatDistance => _retreatDistance;

        public override bool CanExecuteFromPosition(
            BattleSession session,
            Unit caster,
            HexCoord castPos,
            HexCoord targetCoord)
        {
            if (session == null || caster == null || !caster.IsAlive || caster.HasActed || !IsReady)
            {
                return false;
            }

            if (!session.Grid.IsInBounds(castPos) || !session.Grid.IsInBounds(targetCoord))
            {
                return false;
            }

            HexTile castTile = session.Grid.GetTile(castPos);
            int effectiveMaxRange = GetEffectiveSkillMaxRange(caster, castTile.TerrainType);
            int distance = castPos.DistanceTo(targetCoord);
            if (distance < MinRange || distance > effectiveMaxRange)
            {
                return false;
            }

            Unit target = session.Grid.GetTile(targetCoord).Occupant;
            return target != null && target.IsAlive && target.Faction != caster.Faction;
        }

        public override SkillPreview PreviewEffect(
            BattleSession session,
            Unit caster,
            HexCoord castPos,
            HexCoord targetCoord)
        {
            if (!CanExecuteFromPosition(session, caster, castPos, targetCoord))
            {
                return new SkillPreview(SkillType.RetreatShot);
            }

            Unit target = session.Grid.GetTile(targetCoord).Occupant;
            int expectedDamage = _ruleEngine.CalculateSkillDamageFromPosition(
                session,
                caster,
                castPos,
                target,
                _damageMultiplier);
            List<HexCoord> retreatPath = ComputeValidRetreatPath(session.Grid, caster, castPos, targetCoord);

            return new SkillPreview(
                SkillType.RetreatShot,
                estimatedDamage: expectedDamage,
                affectedTargetsCount: 1,
                retreatDistance: retreatPath.Count - 1);
        }

        public override SkillExecutionResult Execute(
            BattleSession session,
            Unit caster,
            HexCoord targetCoord)
        {
            if (!CanExecute(session, caster, targetCoord))
            {
                throw new InvalidMoveException(
                    $"Unit '{caster?.Id}' cannot execute {SkillId} on target {targetCoord}.");
            }

            HexCoord startPos = caster.Position;
            Unit target = session.Grid.GetTile(targetCoord).Occupant;
            int damage = _ruleEngine.CalculateSkillDamage(session, caster, target, _damageMultiplier);

            bool wasEnraged = target.IsEnragedPhase;
            _ruleEngine.ApplyHitDamage(target, damage);
            bool bossPhaseChanged = !wasEnraged && target.IsEnragedPhase;
            bool defeated = !target.IsAlive;
            if (defeated && target.Faction == Faction.Enemy)
            {
                session.Metrics.RecordKill();
            }

            // Compute retreat path opposite to caster -> target and stop before Obstacle, bounds, or occupied tile
            List<HexCoord> retreatPath = ComputeValidRetreatPath(session.Grid, caster, startPos, targetCoord);
            HexCoord finalPos = retreatPath[retreatPath.Count - 1];
            if (finalPos != startPos)
            {
                session.Grid.MoveUnit(caster, finalPos);
                caster.ForceDisplaceTo(finalPos);
            }

            ConsumeUseAndTriggerCooldown();

            var hits = new[]
            {
                new SkillHitRecord(target.Id, target.Position, damage, defeated, bossPhaseChanged)
            };

            return new SkillExecutionResult(
                caster.Id,
                SkillId,
                SkillType.RetreatShot,
                targetCoord,
                target.Id,
                skillDamage: damage,
                collisionDamage: 0,
                healAmount: 0,
                targetDisplaced: false,
                displacedTo: target.Position,
                bossPhaseChanged: bossPhaseChanged,
                targetDefeated: defeated,
                hits: hits,
                casterMovePath: retreatPath);
        }

        private int GetEffectiveSkillMaxRange(Unit caster, TerrainType castTerrain)
        {
            int terrainRangeBonus = Math.Max(0, caster.GetEffectiveMaxRange(castTerrain) - caster.MaxRange);
            return MaxRange + terrainRangeBonus;
        }

        private List<HexCoord> ComputeValidRetreatPath(
            HexGrid grid,
            Unit caster,
            HexCoord castPos,
            HexCoord targetCoord)
        {
            var path = new List<HexCoord>(_retreatDistance + 1) { castPos };
            IReadOnlyList<HexCoord> candidateSteps = castPos.GetRetreatStepPath(targetCoord, _retreatDistance);

            for (int i = 0; i < candidateSteps.Count; i++)
            {
                HexCoord stepCoord = candidateSteps[i];
                if (!grid.IsInBounds(stepCoord))
                {
                    break;
                }

                HexTile tile = grid.GetTile(stepCoord);
                if (!tile.IsPassable)
                {
                    break;
                }

                // Stop before any occupied tile (treat caster's own original tile as vacated if simulating)
                if (tile.Occupant != null && !ReferenceEquals(tile.Occupant, caster))
                {
                    break;
                }

                path.Add(stepCoord);
            }

            return path;
        }
    }
}
