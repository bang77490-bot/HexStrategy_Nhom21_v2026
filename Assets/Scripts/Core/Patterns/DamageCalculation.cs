using System;
using HexStrategy.Core.Entities;

namespace HexStrategy.Core.Patterns
{
    public readonly struct DamageCalculation
    {
        private readonly int _baseAtk;
        private readonly int _baseDef;
        private readonly double _attackMultiplier;
        private readonly int _defenseBonus;
        private readonly double _guardReduction;
        private readonly TriangleRelation _triangleRelation;
        private readonly bool _isFlanking;
        private readonly bool _hasHillAttackBonus;
        private readonly int _attackerRemainingMp;
        private readonly int _mpAttackBonusPercent;

        public DamageCalculation(
            int baseAtk,
            int baseDef,
            double attackMultiplier,
            int defenseBonus,
            double guardReduction,
            TriangleRelation triangleRelation,
            bool isFlanking,
            bool hasHillAttackBonus,
            int attackerRemainingMp = 0,
            int mpAttackBonusPercent = 0)
        {
            _baseAtk = baseAtk;
            _baseDef = baseDef;
            _attackMultiplier = attackMultiplier;
            _defenseBonus = defenseBonus;
            _guardReduction = guardReduction;
            _triangleRelation = triangleRelation;
            _isFlanking = isFlanking;
            _hasHillAttackBonus = hasHillAttackBonus;
            _attackerRemainingMp = attackerRemainingMp > 0 ? attackerRemainingMp : 0;
            _mpAttackBonusPercent = mpAttackBonusPercent > 0 ? mpAttackBonusPercent : 0;
        }

        public int BaseAtk => _baseAtk;
        public int BaseDef => _baseDef;
        public double AttackMultiplier => _attackMultiplier;
        public int DefenseBonus => _defenseBonus;
        public double GuardReduction => _guardReduction;
        public TriangleRelation TriangleRelation => _triangleRelation;
        public bool IsFlanking => _isFlanking;
        public bool HasHillAttackBonus => _hasHillAttackBonus;
        public int AttackerRemainingMp => _attackerRemainingMp;
        public int MpAttackBonusPercent => _mpAttackBonusPercent;

        public DamageCalculation WithAttackMultiplier(double factor)
        {
            return new DamageCalculation(
                _baseAtk,
                _baseDef,
                _attackMultiplier * factor,
                _defenseBonus,
                _guardReduction,
                _triangleRelation,
                _isFlanking,
                _hasHillAttackBonus,
                _attackerRemainingMp,
                _mpAttackBonusPercent);
        }

        public DamageCalculation WithRemainingMpBonus(int remainingMp, double factor, int bonusPercent)
        {
            return new DamageCalculation(
                _baseAtk,
                _baseDef,
                _attackMultiplier * factor,
                _defenseBonus,
                _guardReduction,
                _triangleRelation,
                _isFlanking,
                _hasHillAttackBonus,
                remainingMp,
                bonusPercent);
        }

        public DamageCalculation WithTriangleRelation(TriangleRelation relation, double factor)
        {
            return new DamageCalculation(
                _baseAtk,
                _baseDef,
                _attackMultiplier * factor,
                _defenseBonus,
                _guardReduction,
                relation,
                _isFlanking,
                _hasHillAttackBonus,
                _attackerRemainingMp,
                _mpAttackBonusPercent);
        }

        public DamageCalculation WithTerrainModifiers(int defenseBonus, double attackFactor, bool hasHillBonus)
        {
            return new DamageCalculation(
                _baseAtk,
                _baseDef,
                _attackMultiplier * attackFactor,
                _defenseBonus + defenseBonus,
                _guardReduction,
                _triangleRelation,
                _isFlanking,
                _hasHillAttackBonus || hasHillBonus,
                _attackerRemainingMp,
                _mpAttackBonusPercent);
        }

        public DamageCalculation WithFlanking(double factor)
        {
            return new DamageCalculation(
                _baseAtk,
                _baseDef,
                _attackMultiplier * factor,
                _defenseBonus,
                _guardReduction,
                _triangleRelation,
                true,
                _hasHillAttackBonus,
                _attackerRemainingMp,
                _mpAttackBonusPercent);
        }

        public DamageCalculation WithDefenseBonus(int bonus)
        {
            return new DamageCalculation(
                _baseAtk,
                _baseDef,
                _attackMultiplier,
                _defenseBonus + bonus,
                _guardReduction,
                _triangleRelation,
                _isFlanking,
                _hasHillAttackBonus,
                _attackerRemainingMp,
                _mpAttackBonusPercent);
        }

        public DamageCalculation WithGuardReduction(double reduction)
        {
            double clamped = reduction < 0.0 ? 0.0 : (reduction > 1.0 ? 1.0 : reduction);
            return new DamageCalculation(
                _baseAtk,
                _baseDef,
                _attackMultiplier,
                _defenseBonus,
                clamped,
                _triangleRelation,
                _isFlanking,
                _hasHillAttackBonus,
                _attackerRemainingMp,
                _mpAttackBonusPercent);
        }

        /// <summary>
        /// Applies R04 deterministic two-stage floor damage formula, honoring 100% damage immunity (0 final damage):
        /// If GuardReduction >= 1.0 -> FinalDmg = 0
        /// Otherwise: RawDmg = max(minFinalDamage, floor(BaseAtk * AttackMultiplier) - (BaseDef + DefenseBonus))
        ///            FinalDmg = max(minFinalDamage, floor(RawDmg * (1 - GuardReduction)))
        /// </summary>
        public int ComputeFinalDamage(int minFinalDamage)
        {
            if (_guardReduction >= 1.0)
            {
                return 0;
            }

            int effectiveMin = Math.Max(1, minFinalDamage);
            double effectiveAtk = _baseAtk * _attackMultiplier;
            int flooredAtk = (int)Math.Floor(Math.Round(effectiveAtk, 6));
            int effectiveDef = _baseDef + _defenseBonus;
            int rawDamage = Math.Max(effectiveMin, flooredAtk - effectiveDef);

            if (_guardReduction <= 0.0)
            {
                return rawDamage;
            }

            double reduced = rawDamage * (1.0 - _guardReduction);
            return Math.Max(effectiveMin, (int)Math.Floor(Math.Round(reduced, 6)));
        }
    }
}
