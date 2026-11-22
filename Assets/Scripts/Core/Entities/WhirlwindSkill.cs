using System;
using System.Collections.Generic;
using HexStrategy.Core.Exceptions;
using HexStrategy.Core.Rules;

namespace HexStrategy.Core.Entities
{
    /// <summary>
    /// AxeUnit Skill 2 (Đòn chém quay): Deals damage to ALL opposing units on the 6 adjacent hexes
    /// surrounding the caster without triggering melee counterattacks, and heals the caster
    /// per enemy target struck (clamped to MaxHp).
    /// </summary>
    public sealed class WhirlwindSkill : SkillBase
    {
        private readonly float _damageMultiplier;
        private readonly int _healPerTargetHit;
        private readonly RuleEngine _ruleEngine;

        public WhirlwindSkill(
            string skillId,
            int maxCooldown,
            int minRange,
            int maxRange,
            float damageMultiplier,
            RuleEngine ruleEngine,
            int maxUsesPerBattle = 0,
            int healPerTargetHit = 0)
            : base(skillId, SkillType.Whirlwind, maxCooldown, minRange, maxRange, maxUsesPerBattle)
        {
            if (damageMultiplier <= 0f)
            {
                throw new InvalidLevelDataException(
                    $"WhirlwindSkill '{skillId}' damageMultiplier must be > 0, got {damageMultiplier}.");
            }

            if (healPerTargetHit < 0)
            {
                throw new InvalidLevelDataException(
                    $"WhirlwindSkill '{skillId}' healPerTargetHit cannot be negative, got {healPerTargetHit}.");
            }

            _damageMultiplier = damageMultiplier;
            _healPerTargetHit = healPerTargetHit;
            _ruleEngine = ruleEngine ?? throw new ArgumentNullException(nameof(ruleEngine));
        }

        public int HealPerTargetHit => _healPerTargetHit;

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

            return CollectAdjacentEnemies(session.Grid, caster, castPos).Count > 0;
        }

        public override SkillPreview PreviewEffect(
            BattleSession session,
            Unit caster,
            HexCoord castPos,
            HexCoord targetCoord)
        {
            if (!CanExecuteFromPosition(session, caster, castPos, targetCoord))
            {
                return new SkillPreview(SkillType.Whirlwind);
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

            int estimatedHeal = _healPerTargetHit > 0
                ? Math.Min(caster.MaxHp - caster.CurrentHp, targets.Count * _healPerTargetHit)
                : 0;

            return new SkillPreview(
                SkillType.Whirlwind,
                estimatedDamage: totalDamage,
                estimatedHeal: estimatedHeal,
                affectedTargetsCount: targets.Count);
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

            int actualHeal = (_healPerTargetHit > 0 && targets.Count > 0)
                ? caster.Heal(targets.Count * _healPerTargetHit)
                : 0;

            ConsumeUseAndTriggerCooldown();

            string primaryTargetId = hits.Count > 0 ? hits[0].TargetUnitId : null;
            return new SkillExecutionResult(
                caster.Id,
                SkillId,
                SkillType.Whirlwind,
                targetCoord,
                primaryTargetId,
                skillDamage: totalDamage,
                healAmount: actualHeal,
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
