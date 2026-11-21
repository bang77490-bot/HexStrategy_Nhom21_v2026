using System;
using System.Collections.Generic;
using HexStrategy.Core.Exceptions;
using HexStrategy.Core.Interfaces;

namespace HexStrategy.Core.Entities
{
    public sealed class BossUnit : Unit
    {
        private bool _isEnragedPhase;
        private readonly float _enrageThreshold;

        public BossUnit(
            string id,
            Faction faction,
            HexCoord position,
            int maxHp,
            int atk,
            int def,
            int movePoints,
            int minRange,
            int maxRange,
            float enrageThreshold,
            AIType? aiType,
            IReadOnlyList<ISkill> skills,
            bool canMeleeCounter = true)
            : base(
                id,
                faction,
                UnitClass.Boss,
                WeaponType.BossHeavy,
                position,
                maxHp,
                atk,
                def,
                movePoints,
                minRange,
                maxRange,
                aiType,
                skills,
                canMeleeCounter)
        {
            if (enrageThreshold <= 0f || enrageThreshold >= 1f)
            {
                throw new InvalidLevelDataException(
                    $"BossUnit '{id}' enrageThreshold must be in (0, 1), got {enrageThreshold}.");
            }

            _enrageThreshold = enrageThreshold;
            _isEnragedPhase = false;
        }

        public override bool IsEnragedPhase => _isEnragedPhase;
        public float EnrageThreshold => _enrageThreshold;

        public override void TakeDamage(int amount)
        {
            base.TakeDamage(amount);
            EvaluatePhaseShift();
        }

        public void RestoreEnragedState(bool isEnraged)
        {
            _isEnragedPhase = isEnraged;
            EvaluatePhaseShift();
        }

        private void EvaluatePhaseShift()
        {
            if (_isEnragedPhase || !IsAlive)
            {
                return;
            }

            if (Math.Abs(_enrageThreshold - 0.5f) < 1e-6f)
            {
                if (CurrentHp * 2 <= MaxHp)
                {
                    _isEnragedPhase = true;
                }
            }
            else if (CurrentHp <= Math.Round(MaxHp * (double)_enrageThreshold, 6))
            {
                _isEnragedPhase = true;
            }
        }
    }
}
