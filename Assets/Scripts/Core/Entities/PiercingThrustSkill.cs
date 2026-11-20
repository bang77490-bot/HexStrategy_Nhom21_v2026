using System;
using System.Collections.Generic;
using HexStrategy.Core.Exceptions;
using HexStrategy.Core.Rules;

namespace HexStrategy.Core.Entities
{
    /// <summary>
    /// LanceUnit Skill 2 (Đòn đâm xa): Thrusts in a straight line of length 2 along one of the 6 hex directions,
    /// damaging all opposing units standing on those tiles. Blocked immediately if an Obstacle tile intercepts the line.
    /// </summary>
    public sealed class PiercingThrustSkill : SkillBase
    {
        private readonly float _damageMultiplier;
        private readonly int _lineLength;
        private readonly RuleEngine _ruleEngine;

        public PiercingThrustSkill(
            string skillId,
            int maxCooldown,
            int minRange,
            int maxRange,
            float damageMultiplier,
            int lineLength,
            RuleEngine ruleEngine,
            int maxUsesPerBattle = 0)
            : base(skillId, SkillType.PiercingThrust, maxCooldown, minRange, maxRange, maxUsesPerBattle)
        {
            if (damageMultiplier <= 0f)
            {
                throw new InvalidLevelDataException(
                    $"PiercingThrustSkill '{skillId}' damageMultiplier must be > 0, got {damageMultiplier}.");
            }

            if (lineLength < 2)
            {
                throw new InvalidLevelDataException(
                    $"PiercingThrustSkill '{skillId}' lineLength must be >= 2, got {lineLength}.");
            }

            _damageMultiplier = damageMultiplier;
            _lineLength = lineLength;
            _ruleEngine = ruleEngine ?? throw new ArgumentNullException(nameof(ruleEngine));
        }

        public int LineLength => _lineLength;

        public override bool CanExecuteFromPosition(
            BattleSession session,
            Unit caster,
            HexCoord castPos,
            HexCoord targetCoord)
        {
            if (!base.CanExecuteFromPosition(session, caster, castPos, targetCoord))
            {
                return false;
            }

            if (!castPos.TryGetRayDirection(targetCoord, _lineLength, out HexCoord direction, out int selectedStep))
            {
                return false;
            }

            // Selected tile and every tile before it on the ray must be passable (not blocked by Obstacle)
            for (int step = 1; step <= selectedStep; step++)
            {
                HexCoord rayCoord = new HexCoord(castPos.Q + direction.Q * step, castPos.R + direction.R * step);
                if (!session.Grid.IsInBounds(rayCoord) || !session.Grid.GetTile(rayCoord).IsPassable)
                {
                    return false;
                }
            }

            List<Unit> enemiesOnRay = CollectRayEnemies(session.Grid, caster, castPos, direction);
            return enemiesOnRay.Count > 0;
        }

        public override SkillPreview PreviewEffect(
            BattleSession session,
            Unit caster,
            HexCoord castPos,
            HexCoord targetCoord)
        {
            if (!CanExecuteFromPosition(session, caster, castPos, targetCoord))
            {
                return new SkillPreview(SkillType.PiercingThrust);
            }

            castPos.TryGetRayDirection(targetCoord, _lineLength, out HexCoord direction, out _);
            List<Unit> enemiesOnRay = CollectRayEnemies(session.Grid, caster, castPos, direction);
            int totalDamage = 0;
            for (int i = 0; i < enemiesOnRay.Count; i++)
            {
                totalDamage += _ruleEngine.CalculateSkillDamageFromPosition(
                    session,
                    caster,
                    castPos,
                    enemiesOnRay[i],
                    _damageMultiplier);
            }

            return new SkillPreview(
                SkillType.PiercingThrust,
                estimatedDamage: totalDamage,
                affectedTargetsCount: enemiesOnRay.Count);
        }

        public override SkillExecutionResult Execute(
            BattleSession session,
            Unit caster,
            HexCoord targetCoord)
        {
            if (!CanExecute(session, caster, targetCoord))
            {
                throw new InvalidMoveException(
                    $"Unit '{caster?.Id}' cannot execute {SkillId} toward {targetCoord}.");
            }

            caster.Position.TryGetRayDirection(targetCoord, _lineLength, out HexCoord direction, out _);
            List<Unit> enemiesOnRay = CollectRayEnemies(session.Grid, caster, caster.Position, direction);

            var hits = new List<SkillHitRecord>(enemiesOnRay.Count);
            int totalDamage = 0;
            bool anyBossPhaseChanged = false;
            bool anyDefeated = false;

            for (int i = 0; i < enemiesOnRay.Count; i++)
            {
                Unit target = enemiesOnRay[i];
                int dmg = _ruleEngine.CalculateSkillDamage(session, caster, target, _damageMultiplier);
                bool wasEnraged = target.IsEnragedPhase;
                _ruleEngine.ApplyHitDamage(target, dmg);

                bool bossPhaseChanged = !wasEnraged && target.IsEnragedPhase;
                bool defeated = !target.IsAlive;
                if (defeated && target.Faction == Faction.Enemy)
                {
                    session.Metrics.RecordKill();
                }

                totalDamage += dmg;
                anyBossPhaseChanged |= bossPhaseChanged;
                anyDefeated |= defeated;

                hits.Add(new SkillHitRecord(target.Id, target.Position, dmg, defeated, bossPhaseChanged));
            }

            ConsumeUseAndTriggerCooldown();

            string primaryTargetId = hits.Count > 0 ? hits[0].TargetUnitId : null;
            return new SkillExecutionResult(
                caster.Id,
                SkillId,
                SkillType.PiercingThrust,
                targetCoord,
                primaryTargetId,
                skillDamage: totalDamage,
                collisionDamage: 0,
                healAmount: 0,
                targetDisplaced: false,
                displacedTo: targetCoord,
                bossPhaseChanged: anyBossPhaseChanged,
                targetDefeated: anyDefeated,
                hits: hits);
        }

        private List<Unit> CollectRayEnemies(HexGrid grid, Unit caster, HexCoord castPos, HexCoord direction)
        {
            var targets = new List<Unit>(_lineLength);
            for (int step = 1; step <= _lineLength; step++)
            {
                HexCoord rayCoord = new HexCoord(castPos.Q + direction.Q * step, castPos.R + direction.R * step);
                if (!grid.IsInBounds(rayCoord))
                {
                    break;
                }

                HexTile tile = grid.GetTile(rayCoord);
                if (!tile.IsPassable)
                {
                    // Obstacle stops the piercing lance thrust immediately
                    break;
                }

                Unit occupant = tile.Occupant;
                if (occupant != null && occupant.IsAlive && occupant.Faction != caster.Faction)
                {
                    targets.Add(occupant);
                }
            }

            return targets;
        }
    }
}
