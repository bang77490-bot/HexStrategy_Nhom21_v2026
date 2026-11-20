using System;
using HexStrategy.Core.Exceptions;
using HexStrategy.Core.Rules;

namespace HexStrategy.Core.Entities
{
    public sealed class PushSkill : SkillBase
    {
        private readonly float _damageMultiplier;
        private readonly int _pushDistance;
        private readonly int _collisionDamage;
        private readonly RuleEngine _ruleEngine;

        public PushSkill(
            string skillId,
            int maxCooldown,
            int minRange,
            int maxRange,
            float damageMultiplier,
            int pushDistance,
            int collisionDamage,
            RuleEngine ruleEngine)
            : base(skillId, SkillType.Push, maxCooldown, minRange, maxRange)
        {
            if (damageMultiplier <= 0f)
            {
                throw new InvalidLevelDataException(
                    $"PushSkill '{skillId}' damageMultiplier must be > 0, got {damageMultiplier}.");
            }

            if (pushDistance < 1)
            {
                throw new InvalidLevelDataException(
                    $"PushSkill '{skillId}' pushDistance must be >= 1, got {pushDistance}.");
            }

            if (collisionDamage < 0)
            {
                throw new InvalidLevelDataException(
                    $"PushSkill '{skillId}' collisionDamage cannot be negative, got {collisionDamage}.");
            }

            _ruleEngine = ruleEngine ?? throw new ArgumentNullException(nameof(ruleEngine));
            _damageMultiplier = damageMultiplier;
            _pushDistance = pushDistance;
            _collisionDamage = collisionDamage;
        }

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

            if (castPos.DistanceTo(targetCoord) != 1)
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
                return new SkillPreview(SkillType.Push, 0, 0, false, false, false, false, 0f);
            }

            HexTile targetTile = session.Grid.GetTile(targetCoord);
            Unit target = targetTile.Occupant;
            int skillDmg = _ruleEngine.CalculateSkillDamageFromPosition(
                session,
                caster,
                castPos,
                target,
                _damageMultiplier);

            bool causesCollision = false;
            bool displacesTarget = false;
            int estimatedTotalDamage = skillDmg;

            if (target.CurrentHp > skillDmg)
            {
                HexCoord direction = castPos.GetUnitDirectionTo(targetCoord);
                HexCoord simulatedPos = targetCoord;
                for (int step = 0; step < _pushDistance; step++)
                {
                    HexCoord nextCoord = simulatedPos.Add(direction);
                    if (!CanPushTargetInto(session.Grid, caster, castPos, nextCoord))
                    {
                        causesCollision = true;
                        estimatedTotalDamage += _ruleEngine.PreviewCollisionDamage(target, _collisionDamage);
                        break;
                    }

                    displacesTarget = true;
                    simulatedPos = nextCoord;
                }
            }

            bool displacesFromDefPoint = displacesTarget && targetTile.IsDefensePoint;
            bool displacesFromDefTerrain = displacesTarget &&
                (targetTile.TerrainType == TerrainType.Forest || targetTile.TerrainType == TerrainType.Hill);

            return new SkillPreview(
                SkillType.Push,
                estimatedTotalDamage,
                0,
                causesCollision,
                displacesTarget,
                displacesFromDefPoint,
                displacesFromDefTerrain,
                0f);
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

            Unit target = session.Grid.GetTile(targetCoord).Occupant;
            int skillDamage = _ruleEngine.CalculateSkillDamage(session, caster, target, _damageMultiplier);
            bool wasEnraged = target.IsEnragedPhase;

            target.TakeDamage(skillDamage);

            int collisionDamageApplied = 0;
            bool targetDisplaced = false;
            HexCoord finalTargetPos = target.Position;

            if (target.IsAlive)
            {
                HexCoord direction = caster.Position.GetUnitDirectionTo(targetCoord);
                for (int step = 0; step < _pushDistance; step++)
                {
                    HexCoord nextCoord = target.Position.Add(direction);
                    if (!session.Grid.IsInBounds(nextCoord) || !session.Grid.GetTile(nextCoord).CanStopOn())
                    {
                        collisionDamageApplied = _ruleEngine.ApplyCollisionDamage(target, _collisionDamage);
                        session.Metrics.RecordCollision();
                        break;
                    }

                    session.Grid.MoveUnit(target, nextCoord);
                    target.ForceDisplaceTo(nextCoord);
                    targetDisplaced = true;
                    finalTargetPos = nextCoord;
                }
            }

            bool bossPhaseChanged = !wasEnraged && target.IsEnragedPhase;
            bool targetDefeated = !target.IsAlive;
            if (targetDefeated && target.Faction == Faction.Enemy)
            {
                session.Metrics.RecordKill();
            }

            TriggerCooldown();

            return new SkillExecutionResult(
                caster.Id,
                SkillId,
                SkillType.Push,
                targetCoord,
                target.Id,
                skillDamage,
                collisionDamageApplied,
                0,
                targetDisplaced,
                finalTargetPos,
                bossPhaseChanged,
                targetDefeated);
        }

        private static bool CanPushTargetInto(HexGrid grid, Unit caster, HexCoord castPos, HexCoord nextCoord)
        {
            if (!grid.IsInBounds(nextCoord))
            {
                return false;
            }

            HexTile nextTile = grid.GetTile(nextCoord);
            if (!nextTile.IsPassable)
            {
                return false;
            }

            if (nextCoord == castPos)
            {
                return false;
            }

            if (nextTile.Occupant != null && !ReferenceEquals(nextTile.Occupant, caster))
            {
                return false;
            }

            return true;
        }
    }
}
