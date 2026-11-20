using System;
using System.Collections.Generic;
using HexStrategy.Core.Exceptions;
using HexStrategy.Core.Rules;

namespace HexStrategy.Core.Entities
{
    /// <summary>
    /// Player Tactical Skill 2 (Mưa Tên Lửa — Fire Arrow Volley):
    /// Targets a hex within extended tactical range of the player army and rains fire arrows
    /// dealing AoE combat damage to all opposing units in the target area.
    /// Does not alter battlefield terrain.
    /// </summary>
    public sealed class FireArrowVolleySkill : SkillBase
    {
        public const string CommanderCasterId = "PLAYER_COMMANDER";

        private readonly int _baseDamage;
        private readonly int _aoeRadius;
        private readonly RuleEngine _ruleEngine;

        public FireArrowVolleySkill(
            string skillId,
            int maxCooldown,
            int minRange,
            int maxRange,
            int baseDamage,
            int aoeRadius,
            RuleEngine ruleEngine,
            int maxUsesPerBattle = 0)
            : base(skillId, SkillType.FireArrowVolley, maxCooldown, minRange, maxRange, maxUsesPerBattle)
        {
            if (baseDamage <= 0)
            {
                throw new InvalidLevelDataException(
                    $"FireArrowVolleySkill '{skillId}' baseDamage must be > 0, got {baseDamage}.");
            }

            if (aoeRadius < 1)
            {
                throw new InvalidLevelDataException(
                    $"FireArrowVolleySkill '{skillId}' aoeRadius must be >= 1, got {aoeRadius}.");
            }

            _baseDamage = baseDamage;
            _aoeRadius = aoeRadius;
            _ruleEngine = ruleEngine ?? throw new ArgumentNullException(nameof(ruleEngine));
        }

        public int BaseDamage => _baseDamage;
        public int AoeRadius => _aoeRadius;

        public override bool CanExecute(BattleSession session, Unit caster, HexCoord targetCoord)
        {
            if (caster != null)
            {
                return CanExecuteFromPosition(session, caster, caster.Position, targetCoord);
            }

            if (session == null || !IsReady || !session.Grid.IsInBounds(targetCoord))
            {
                return false;
            }

            if (!IsWithinPlayerArmyRange(session, targetCoord))
            {
                return false;
            }

            return HasOpposingUnitInArea(session.Grid, targetCoord, Faction.Player);
        }

        public override bool CanExecuteFromPosition(
            BattleSession session,
            Unit caster,
            HexCoord castPos,
            HexCoord targetCoord)
        {
            if (caster == null)
            {
                return CanExecute(session, null, targetCoord);
            }

            if (!base.CanExecuteFromPosition(session, caster, castPos, targetCoord))
            {
                return false;
            }

            return HasOpposingUnitInArea(session.Grid, targetCoord, caster.Faction);
        }

        public override SkillPreview PreviewEffect(
            BattleSession session,
            Unit caster,
            HexCoord castPos,
            HexCoord targetCoord)
        {
            bool canCast = caster != null
                ? CanExecuteFromPosition(session, caster, castPos, targetCoord)
                : CanExecute(session, null, targetCoord);

            if (!canCast)
            {
                return new SkillPreview(SkillType.FireArrowVolley);
            }

            Faction casterFaction = caster != null ? caster.Faction : Faction.Player;
            List<Unit> enemies = CollectOpposingUnitsInArea(session.Grid, targetCoord, casterFaction);
            int totalDamage = 0;

            for (int i = 0; i < enemies.Count; i++)
            {
                totalDamage += _ruleEngine.CalculateTacticalSkillDamage(session, enemies[i], _baseDamage);
            }

            return new SkillPreview(
                SkillType.FireArrowVolley,
                estimatedDamage: totalDamage,
                affectedTargetsCount: enemies.Count);
        }

        public override SkillExecutionResult Execute(
            BattleSession session,
            Unit caster,
            HexCoord targetCoord)
        {
            if (!CanExecute(session, caster, targetCoord))
            {
                throw new InvalidMoveException(
                    $"Cannot execute {SkillId} at {targetCoord} (out of range, cooldown, or no enemy in target area).");
            }

            Faction casterFaction = caster != null ? caster.Faction : Faction.Player;
            string casterId = caster != null ? caster.Id : CommanderCasterId;
            List<Unit> enemies = CollectOpposingUnitsInArea(session.Grid, targetCoord, casterFaction);

            var hits = new List<SkillHitRecord>(enemies.Count);
            int totalDamage = 0;
            bool anyBossPhaseChanged = false;
            bool anyDefeated = false;

            for (int i = 0; i < enemies.Count; i++)
            {
                Unit target = enemies[i];
                int dmg = _ruleEngine.CalculateTacticalSkillDamage(session, target, _baseDamage);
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
                casterId,
                SkillId,
                SkillType.FireArrowVolley,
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

        private bool IsWithinPlayerArmyRange(BattleSession session, HexCoord targetCoord)
        {
            IReadOnlyList<Unit> alivePlayers = session.GetAliveUnits(Faction.Player);
            for (int i = 0; i < alivePlayers.Count; i++)
            {
                int dist = alivePlayers[i].Position.DistanceTo(targetCoord);
                if (dist >= MinRange && dist <= MaxRange)
                {
                    return true;
                }
            }

            return false;
        }

        private bool HasOpposingUnitInArea(HexGrid grid, HexCoord center, Faction casterFaction)
        {
            foreach (KeyValuePair<HexCoord, HexTile> kv in grid.Tiles)
            {
                if (center.DistanceTo(kv.Key) <= _aoeRadius)
                {
                    Unit occupant = kv.Value.Occupant;
                    if (occupant != null && occupant.IsAlive && occupant.Faction != casterFaction)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private List<Unit> CollectOpposingUnitsInArea(HexGrid grid, HexCoord center, Faction casterFaction)
        {
            var targets = new List<Unit>();
            foreach (KeyValuePair<HexCoord, HexTile> kv in grid.Tiles)
            {
                if (center.DistanceTo(kv.Key) <= _aoeRadius)
                {
                    Unit occupant = kv.Value.Occupant;
                    if (occupant != null && occupant.IsAlive && occupant.Faction != casterFaction)
                    {
                        targets.Add(occupant);
                    }
                }
            }

            targets.Sort((a, b) => string.Compare(a.Id, b.Id, StringComparison.Ordinal));
            return targets;
        }
    }
}
