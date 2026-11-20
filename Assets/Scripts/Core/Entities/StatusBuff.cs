using System;
using HexStrategy.Core.Exceptions;

namespace HexStrategy.Core.Entities
{
    public sealed class StatusBuff
    {
        private readonly BuffType _buffType;
        private readonly float _damageReduction;
        private int _remainingRounds;

        public StatusBuff(BuffType buffType, float damageReduction, int remainingRounds)
        {
            if (damageReduction < 0f || damageReduction >= 1f)
            {
                throw new InvalidMoveException(
                    $"StatusBuff damageReduction must be in [0, 1), got {damageReduction}.");
            }

            if (remainingRounds < 0)
            {
                throw new InvalidMoveException(
                    $"StatusBuff remainingRounds cannot be negative, got {remainingRounds}.");
            }

            _buffType = buffType;
            _damageReduction = damageReduction;
            _remainingRounds = remainingRounds;
        }

        public BuffType BuffType => _buffType;
        public float DamageReduction => _damageReduction;
        public int RemainingRounds => _remainingRounds;
        public bool IsExpired => _remainingRounds <= 0;

        public void TickRound()
        {
            _remainingRounds = Math.Max(0, _remainingRounds - 1);
        }
    }
}
