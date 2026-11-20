using System;
using HexStrategy.Core.Exceptions;

namespace HexStrategy.Core.Entities
{
    public sealed class StatusBuff
    {
        private readonly BuffType _buffType;
        private readonly float _damageReduction;
        private readonly int _defenseBonus;
        private readonly float _attackBonusMultiplier;
        private int _remainingRounds;
        private readonly bool _consumeOnAttack;

        public StatusBuff(
            BuffType buffType,
            float damageReduction,
            int remainingRounds,
            int defenseBonus = 0,
            float attackBonusMultiplier = 0f,
            bool consumeOnAttack = false)
        {
            if (damageReduction < 0f || damageReduction > 1f)
            {
                throw new InvalidMoveException(
                    $"StatusBuff damageReduction must be in [0, 1], got {damageReduction}.");
            }

            if (remainingRounds < 0)
            {
                throw new InvalidMoveException(
                    $"StatusBuff remainingRounds cannot be negative, got {remainingRounds}.");
            }

            if (defenseBonus < 0)
            {
                throw new InvalidMoveException(
                    $"StatusBuff defenseBonus cannot be negative, got {defenseBonus}.");
            }

            if (attackBonusMultiplier < 0f)
            {
                throw new InvalidMoveException(
                    $"StatusBuff attackBonusMultiplier cannot be negative, got {attackBonusMultiplier}.");
            }

            _buffType = buffType;
            _damageReduction = damageReduction;
            _defenseBonus = defenseBonus;
            _attackBonusMultiplier = attackBonusMultiplier;
            _remainingRounds = remainingRounds;
            _consumeOnAttack = consumeOnAttack;
        }

        public BuffType BuffType => _buffType;
        public float DamageReduction => _damageReduction;
        public int DefenseBonus => _defenseBonus;
        public float AttackBonusMultiplier => _attackBonusMultiplier;
        public int RemainingRounds => _remainingRounds;
        public bool ConsumeOnAttack => _consumeOnAttack;
        public bool IsExpired => _remainingRounds <= 0;
        public bool GrantsDamageImmunity => !IsExpired && (_buffType == BuffType.DamageImmunity || _damageReduction >= 1f);

        public void TickRound()
        {
            _remainingRounds = Math.Max(0, _remainingRounds - 1);
        }
    }
}
