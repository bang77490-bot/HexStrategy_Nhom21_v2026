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
        private int _remainingBlocks;
        private readonly bool _hasHitBlockLimit;
        private readonly bool _expiresByRounds;
        private readonly int _movePointsPenalty;
        private bool _pendingNextTurn;

        public StatusBuff(
            BuffType buffType,
            float damageReduction,
            int remainingRounds,
            int defenseBonus = 0,
            float attackBonusMultiplier = 0f,
            bool consumeOnAttack = false,
            int remainingBlocks = 0,
            int movePointsPenalty = 0,
            bool pendingNextTurn = false)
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

            if (remainingBlocks < 0)
            {
                throw new InvalidMoveException(
                    $"StatusBuff remainingBlocks cannot be negative, got {remainingBlocks}.");
            }

            if (movePointsPenalty < 0)
            {
                throw new InvalidMoveException(
                    $"StatusBuff movePointsPenalty cannot be negative, got {movePointsPenalty}.");
            }

            _buffType = buffType;
            _damageReduction = damageReduction;
            _defenseBonus = defenseBonus;
            _attackBonusMultiplier = attackBonusMultiplier;
            _remainingRounds = remainingRounds;
            _consumeOnAttack = consumeOnAttack;
            _remainingBlocks = remainingBlocks;
            _hasHitBlockLimit = remainingBlocks > 0;
            _expiresByRounds = remainingRounds > 0;
            _movePointsPenalty = movePointsPenalty;
            _pendingNextTurn = pendingNextTurn;
        }

        public BuffType BuffType => _buffType;
        public float DamageReduction => _damageReduction;
        public int DefenseBonus => _defenseBonus;
        public float AttackBonusMultiplier => _attackBonusMultiplier;
        public int RemainingRounds => _remainingRounds;
        public bool ConsumeOnAttack => _consumeOnAttack;
        public int RemainingBlocks => _remainingBlocks;
        public int MovePointsPenalty => _movePointsPenalty;
        public bool IsPendingNextTurn => _pendingNextTurn;
        public bool IsActiveThisTurn => !IsExpired && !_pendingNextTurn;
        public bool HasDamageBlock => !IsExpired && _remainingBlocks > 0;

        public bool IsExpired
        {
            get
            {
                if (_hasHitBlockLimit && _remainingBlocks <= 0)
                {
                    return true;
                }

                if (_expiresByRounds && _remainingRounds <= 0)
                {
                    return true;
                }

                return !_hasHitBlockLimit && !_expiresByRounds;
            }
        }

        public bool GrantsDamageImmunity => !IsExpired && (_remainingBlocks > 0 || _buffType == BuffType.DamageImmunity || _damageReduction >= 1f);

        public void TickRound()
        {
            if (_pendingNextTurn)
            {
                _pendingNextTurn = false;
                return;
            }

            if (_expiresByRounds)
            {
                _remainingRounds = Math.Max(0, _remainingRounds - 1);
            }
        }

        public bool TryConsumeHitBlock()
        {
            if (IsExpired || _remainingBlocks <= 0)
            {
                return false;
            }

            _remainingBlocks = Math.Max(0, _remainingBlocks - 1);
            return true;
        }
    }
}
