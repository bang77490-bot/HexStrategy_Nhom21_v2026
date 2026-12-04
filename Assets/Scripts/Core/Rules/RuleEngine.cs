using System;
using HexStrategy.Core.Entities;
using HexStrategy.Core.Exceptions;
using HexStrategy.Core.Interfaces;
using HexStrategy.Core.Patterns;

namespace HexStrategy.Core.Rules
{
    public sealed class RuleEngine
    {
        private readonly BalanceConfig _balance;

        public RuleEngine(BalanceConfig balance)
        {
            _balance = balance ?? throw new ArgumentNullException(nameof(balance));
        }

        public BalanceConfig Balance => _balance;

        public static TriangleRelation GetTriangleRelation(WeaponType attackerWeapon, WeaponType defenderWeapon)
        {
            if ((attackerWeapon == WeaponType.Sword && defenderWeapon == WeaponType.Axe) ||
                (attackerWeapon == WeaponType.Axe && defenderWeapon == WeaponType.Lance) ||
                (attackerWeapon == WeaponType.Lance && defenderWeapon == WeaponType.Sword))
            {
                return TriangleRelation.Advantage;
            }

            if ((attackerWeapon == WeaponType.Axe && defenderWeapon == WeaponType.Sword) ||
                (attackerWeapon == WeaponType.Lance && defenderWeapon == WeaponType.Axe) ||
                (attackerWeapon == WeaponType.Sword && defenderWeapon == WeaponType.Lance))
            {
                return TriangleRelation.Disadvantage;
            }

            return TriangleRelation.Neutral;
        }

        public int ComputeMpAttackBonusPercent(int remainingMovePoints)
        {
            if (remainingMovePoints <= 0 || _balance.Combat.RemainingMpAttackBonusPerPoint <= 0f)
            {
                return 0;
            }

            double bonusFraction = Math.Round((double)_balance.Combat.RemainingMpAttackBonusPerPoint * remainingMovePoints, 6);
            return (int)Math.Round(bonusFraction * 100.0, MidpointRounding.AwayFromZero);
        }

        public IDamageCalculator BuildDamagePipeline(DamageRequest request)
        {
            IDamageCalculator pipeline = new BaseDamageCalculator();
            pipeline = new RemainingMpAttackDecorator(pipeline, _balance.Combat.RemainingMpAttackBonusPerPoint);
            pipeline = new AttackBuffDecorator(pipeline);
            pipeline = new TriangleModifierDecorator(
                pipeline,
                _balance.Combat.TriangleAdvantageMultiplier,
                _balance.Combat.TriangleDisadvantageMultiplier);
            pipeline = new TerrainModifierDecorator(pipeline);

            if (!request.IsCounter && request.IsFlanking)
            {
                pipeline = new FlankingModifierDecorator(pipeline, _balance.Combat.FlankingMultiplier);
            }

            pipeline = new GuardShieldDecorator(pipeline);

            if (request.IsCounter)
            {
                pipeline = new CounterAttackDecorator(pipeline, _balance.Combat.CounterAttackMultiplier);
            }

            return pipeline;
        }

        public CombatPreview CalculateAttackPreview(
            BattleSession session,
            Unit attacker,
            HexCoord attackerPos,
            Unit defender,
            int? attackerRemainingMpOverride = null)
        {
            if (session == null)
            {
                throw new ArgumentNullException(nameof(session));
            }

            if (attacker == null || defender == null)
            {
                throw new InvalidMoveException("Cannot calculate combat preview for null unit.");
            }

            HexTile attackerTile = session.Grid.GetTile(attackerPos);
            HexTile defenderTile = session.Grid.GetTile(defender.Position);
            bool isFlanking = session.Grid.IsFlanking(attacker, attackerPos, defender);

            var primaryRequest = new DamageRequest(
                attacker,
                defender,
                attackerTile,
                defenderTile,
                isFlanking,
                isCounter: false,
                skillDamageMultiplier: 1.0f,
                attackerRemainingMovePoints: attackerRemainingMpOverride);
            DamageCalculation primaryCalc = BuildDamagePipeline(primaryRequest).Evaluate(primaryRequest);
            int expectedDamage = primaryCalc.ComputeFinalDamage(_balance.Combat.MinFinalDamage);
            bool isLethal = expectedDamage >= defender.CurrentHp;

            int distance = attackerPos.DistanceTo(defender.Position);
            bool willTriggerCounter = distance == 1 && !isLethal && defender.CanMeleeCounter;
            int expectedCounterDamage = 0;

            if (willTriggerCounter)
            {
                var counterRequest = new DamageRequest(
                    defender,
                    attacker,
                    defenderTile,
                    attackerTile,
                    isFlanking: false,
                    isCounter: true);
                DamageCalculation counterCalc = BuildDamagePipeline(counterRequest).Evaluate(counterRequest);
                expectedCounterDamage = counterCalc.ComputeFinalDamage(_balance.Combat.MinFinalDamage);
            }

            return new CombatPreview(
                expectedDamage,
                expectedCounterDamage,
                primaryCalc.TriangleRelation,
                primaryCalc.IsFlanking,
                primaryCalc.HasHillAttackBonus,
                willTriggerCounter,
                isLethal,
                primaryCalc.AttackerRemainingMp,
                primaryCalc.MpAttackBonusPercent);
        }

        public CombatResolution ResolveAttack(BattleSession session, Unit attacker, Unit defender)
        {
            if (session == null)
            {
                throw new ArgumentNullException(nameof(session));
            }

            if (attacker == null || defender == null)
            {
                throw new InvalidMoveException("Cannot resolve attack with null attacker or defender.");
            }

            HexTile attackerTile = session.Grid.GetTile(attacker.Position);
            HexTile defenderTile = session.Grid.GetTile(defender.Position);
            bool isFlanking = session.Grid.IsFlanking(attacker, attacker.Position, defender);

            var primaryRequest = new DamageRequest(
                attacker,
                defender,
                attackerTile,
                defenderTile,
                isFlanking,
                isCounter: false);
            DamageCalculation primaryCalc = BuildDamagePipeline(primaryRequest).Evaluate(primaryRequest);
            int primaryDamage = primaryCalc.ComputeFinalDamage(_balance.Combat.MinFinalDamage);

            bool defenderWasEnraged = defender.IsEnragedPhase;
            ApplyHitDamage(defender, primaryDamage);
            attacker.ConsumeAttackBuffs();

            bool bossPhaseChanged = !defenderWasEnraged && defender.IsEnragedPhase;
            string bossPhaseUnitId = bossPhaseChanged ? defender.Id : null;

            if (isFlanking)
            {
                session.Metrics.RecordFlank();
            }

            if (!defender.IsAlive && defender.Faction == Faction.Enemy)
            {
                session.Metrics.RecordKill();
            }

            int counterDamage = 0;
            bool counterTriggered = false;
            int distance = attacker.Position.DistanceTo(defender.Position);
            if (distance == 1 && defender.IsAlive && defender.CanMeleeCounter)
            {
                counterTriggered = true;
                var counterRequest = new DamageRequest(
                    defender,
                    attacker,
                    defenderTile,
                    attackerTile,
                    isFlanking: false,
                    isCounter: true);
                DamageCalculation counterCalc = BuildDamagePipeline(counterRequest).Evaluate(counterRequest);
                counterDamage = counterCalc.ComputeFinalDamage(_balance.Combat.MinFinalDamage);

                bool attackerWasEnraged = attacker.IsEnragedPhase;
                ApplyHitDamage(attacker, counterDamage);

                if (!attackerWasEnraged && attacker.IsEnragedPhase)
                {
                    bossPhaseChanged = true;
                    bossPhaseUnitId = attacker.Id;
                }

                if (!attacker.IsAlive && attacker.Faction == Faction.Enemy)
                {
                    session.Metrics.RecordKill();
                }
            }

            return new CombatResolution(
                attacker.Id,
                defender.Id,
                primaryDamage,
                counterDamage,
                isFlanking,
                bossPhaseChanged,
                bossPhaseUnitId,
                !defender.IsAlive,
                !attacker.IsAlive,
                counterTriggered);
        }

        public void ApplyHitDamage(Unit target, int computedDamage)
        {
            if (target == null)
            {
                throw new InvalidMoveException("Cannot apply hit damage to a null unit.");
            }

            if (computedDamage < 0)
            {
                throw new InvalidMoveException($"Computed damage cannot be negative, got {computedDamage}.");
            }

            if (computedDamage == 0 && target.HasDamageBlock())
            {
                target.TryConsumeDamageBlock();
                return;
            }

            target.TakeDamage(computedDamage);
        }

        public int CalculateSkillDamage(BattleSession session, Unit caster, Unit target, float multiplier)
        {
            if (caster == null)
            {
                throw new InvalidMoveException("Cannot calculate skill damage for null caster.");
            }

            return CalculateSkillDamageFromPosition(session, caster, caster.Position, target, multiplier);
        }

        public int CalculateSkillDamageFromPosition(
            BattleSession session,
            Unit caster,
            HexCoord castPos,
            Unit target,
            float multiplier)
        {
            if (session == null)
            {
                throw new ArgumentNullException(nameof(session));
            }

            if (caster == null || target == null)
            {
                throw new InvalidMoveException("Cannot calculate skill damage for null caster or target.");
            }

            HexTile casterTile = session.Grid.GetTile(castPos);
            HexTile targetTile = session.Grid.GetTile(target.Position);
            var skillRequest = new DamageRequest(
                caster,
                target,
                casterTile,
                targetTile,
                isFlanking: false,
                isCounter: false,
                skillDamageMultiplier: multiplier);
            DamageCalculation calc = BuildDamagePipeline(skillRequest).Evaluate(skillRequest);
            return calc.ComputeFinalDamage(_balance.Combat.MinFinalDamage);
        }

        public int CalculateTacticalSkillDamage(
            BattleSession session,
            Unit target,
            int baseDamage)
        {
            if (session == null)
            {
                throw new ArgumentNullException(nameof(session));
            }

            if (target == null)
            {
                throw new InvalidMoveException("Cannot calculate tactical skill damage for null target.");
            }

            if (baseDamage <= 0)
            {
                throw new InvalidMoveException($"Tactical skill baseDamage must be > 0, got {baseDamage}.");
            }

            if (target.IsDamageImmune())
            {
                return 0;
            }

            HexTile targetTile = session.Grid.GetTile(target.Position);
            int totalDefBonus = targetTile.DefenseBonus + target.GetTotalDefenseBonus();
            double reduction = Math.Round((double)target.GetTotalDamageReduction(), 6);

            var calc = new DamageCalculation(
                baseAtk: baseDamage,
                baseDef: target.Def,
                attackMultiplier: 1.0,
                defenseBonus: totalDefBonus,
                guardReduction: reduction,
                triangleRelation: TriangleRelation.Neutral,
                isFlanking: false,
                hasHillAttackBonus: false);

            return calc.ComputeFinalDamage(_balance.Combat.MinFinalDamage);
        }

        public int CalculateStructureAttackDamage(
            BattleSession session,
            Unit attacker,
            HexCoord attackerPos,
            DefenseStructure structure,
            float skillDamageMultiplier = 1.0f,
            int? attackerRemainingMpOverride = null)
        {
            if (session == null)
            {
                throw new ArgumentNullException(nameof(session));
            }

            if (attacker == null || structure == null)
            {
                throw new InvalidMoveException("Cannot calculate structure attack damage for null attacker or structure.");
            }

            HexTile attackerTile = session.Grid.GetTile(attackerPos);
            HexTile structureTile = session.Grid.GetTile(structure.Position);
            int remainingMp = attackerRemainingMpOverride ?? attacker.RemainingMovePoints;
            if (remainingMp < 0)
            {
                remainingMp = 0;
            }

            double bonusPerMp = _balance.Combat.RemainingMpAttackBonusPerPoint;
            double mpFactor = remainingMp > 0 && bonusPerMp > 0.0
                ? 1.0 + Math.Round(bonusPerMp * remainingMp, 6)
                : 1.0;
            double attackMultiplier =
                Math.Round((double)skillDamageMultiplier, 6) *
                mpFactor *
                Math.Round((double)attacker.GetTotalAttackMultiplier(), 6) *
                Math.Round((double)attackerTile.AttackMultiplier, 6);

            var calc = new DamageCalculation(
                baseAtk: attacker.Atk,
                baseDef: structure.Def,
                attackMultiplier: attackMultiplier,
                defenseBonus: structureTile.DefenseBonus,
                guardReduction: 0.0,
                triangleRelation: TriangleRelation.Neutral,
                isFlanking: false,
                hasHillAttackBonus: attackerTile.AttackMultiplier > 1.0f,
                attackerRemainingMp: remainingMp);

            return calc.ComputeFinalDamage(_balance.Combat.MinFinalDamage);
        }

        public CombatResolution ResolveAttackOnDefenseStructure(
            BattleSession session,
            Unit attacker,
            DefenseStructure structure)
        {
            if (session == null)
            {
                throw new ArgumentNullException(nameof(session));
            }

            if (attacker == null || structure == null || !structure.IsAlive)
            {
                throw new InvalidMoveException("Cannot resolve attack against null or destroyed DefenseStructure.");
            }

            int damage = CalculateStructureAttackDamage(
                session,
                attacker,
                attacker.Position,
                structure,
                skillDamageMultiplier: 1.0f,
                attackerRemainingMpOverride: attacker.RemainingMovePoints);
            structure.TakeDamage(damage);
            attacker.ConsumeAttackBuffs();

            return new CombatResolution(
                attacker.Id,
                structure.Id,
                primaryDamage: damage,
                counterDamage: 0,
                isFlanking: false,
                bossPhaseChanged: false,
                bossPhaseChangedUnitId: null,
                targetDefeated: structure.IsDestroyed,
                attackerDefeated: false,
                counterTriggered: false);
        }
    }
}
