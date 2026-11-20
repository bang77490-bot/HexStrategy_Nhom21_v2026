using System;
using System.Collections.Generic;
using HexStrategy.Core.Exceptions;
using HexStrategy.Core.Rules;

namespace HexStrategy.Core.Entities
{
    /// <summary>
    /// BossUnit Skill 2 (Địa Chấn Thiết Giáp): Unleashes a 6-hex AoE shockwave hitting all adjacent
    /// opposing units and fortifies the Boss with a Guarding armor buff.
    /// </summary>
    public sealed class SiegeQuakeSkill : SkillBase
    {
        private readonly float _damageMultiplier;
        private readonly int _defenseBonus;
        private readonly float _damageReduction;
        private readonly int _durationRounds;
        private readonly RuleEngine _ruleEngine;

        public SiegeQuakeSkill(
            string skillId,
            int maxCooldown,
            int minRange,
            int maxRange,
            float damageMultiplier,
            int defenseBonus,
            float damageReduction,
            int durationRounds,
            RuleEngine ruleEngine,
            int maxUsesPerBattle = 0)
            : base(skillId, SkillType.SiegeQuake, maxCooldown, minRange, maxRange, maxUsesPerBattle)
        {
            if (damageMultiplier <= 0f)
            {
                throw new InvalidLevelDataException(
                    $"SiegeQuakeSkill '{skillId}' damageMultiplier must be > 0, got {damageMultiplier}.");
            }

            if (defenseBonus < 0 || damageReduction < 0f || damageReduction >= 1f || durationRounds < 1)
            {
                throw new InvalidLevelDataException(
                    $"SiegeQuakeSkill '{skillId}' has invalid fortification parameters.");
            }

            _damageMultiplier = damageMultiplier;
            _defenseBonus = defenseBonus;
            _damageReduction = damageReduction;
            _durationRounds = durationRounds;
            _ruleEngine = ruleEngine ?? throw new ArgumentNullException(nameof(ruleEngine));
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

            if (targetCoord != castPos)
            {
                return false;
            }

            // Boss can trigger SiegeQuake when at least 1 enemy is adjacent, OR when enraged in Phase 2 to fortify
            return CollectAdjacentEnemies(session.Grid, caster, castPos).Count > 0 || caster.IsEnragedPhase;
        }

        public override SkillPreview PreviewEffect(
            BattleSession session,
            Unit caster,
            HexCoord castPos,
            HexCoord targetCoord)
        {
            if (!CanExecuteFromPosition(session, caster, castPos, targetCoord))
            {
                return new SkillPreview(SkillType.SiegeQuake);
            }

            List<Unit> targets = CollectAdjacentEnemies(session.Grid, caster, castPos);
            int totalDamage = 0;
            for (int i = 0; i < targets.Count; i++)
            {
                totalDamage += _ruleEngine.CalculateSkillDamageFromPosition(
                    session,
                    caster,
                    castPos,
                    targets[i],
                    _damageMultiplier);
            }

            return new SkillPreview(
                SkillType.SiegeQuake,
                estimatedDamage: totalDamage,
                affectedTargetsCount: targets.Count,
                grantedDamageReduction: _damageReduction,
                grantedDefenseBonus: _defenseBonus,
                durationRounds: _durationRounds);
        }

        public override SkillExecutionResult Execute(
            BattleSession session,
            Unit caster,
            HexCoord targetCoord)
        {
            if (!CanExecute(session, caster, targetCoord))
            {
                throw new InvalidMoveException(
                    $"Unit '{caster?.Id}' cannot execute {SkillId} at {targetCoord}.");
            }

            List<Unit> targets = CollectAdjacentEnemies(session.Grid, caster, caster.Position);
            var hits = new List<SkillHitRecord>(targets.Count);
            int totalDamage = 0;
            bool anyBossPhaseChanged = false;
            bool anyDefeated = false;

            for (int i = 0; i < targets.Count; i++)
            {
                Unit target = targets[i];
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

            caster.ApplyBuff(new StatusBuff(
                BuffType.Guarding,
                _damageReduction,
                _durationRounds,
                defenseBonus: _defenseBonus,
                consumeOnAttack: false));
            ConsumeUseAndTriggerCooldown();

            string primaryTargetId = hits.Count > 0 ? hits[0].TargetUnitId : caster.Id;
            return new SkillExecutionResult(
                caster.Id,
                SkillId,
                SkillType.SiegeQuake,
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

        private static List<Unit> CollectAdjacentEnemies(HexGrid grid, Unit caster, HexCoord castPos)
        {
            var targets = new List<Unit>(HexCoord.Directions.Count);
            for (int i = 0; i < HexCoord.Directions.Count; i++)
            {
                HexCoord neighbor = castPos.Add(HexCoord.Directions[i]);
                if (!grid.IsInBounds(neighbor))
                {
                    continue;
                }

                Unit occupant = grid.GetTile(neighbor).Occupant;
                if (occupant != null && occupant.IsAlive && occupant.Faction != caster.Faction)
                {
                    targets.Add(occupant);
                }
            }

            return targets;
        }
    }
}
