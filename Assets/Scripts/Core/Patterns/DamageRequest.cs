using System;
using HexStrategy.Core.Entities;

namespace HexStrategy.Core.Patterns
{
    public readonly struct DamageRequest
    {
        private readonly Unit _attacker;
        private readonly Unit _defender;
        private readonly HexTile _attackerTile;
        private readonly HexTile _defenderTile;
        private readonly bool _isFlanking;
        private readonly bool _isCounter;
        private readonly float _skillDamageMultiplier;
        private readonly int _attackerRemainingMovePoints;

        public DamageRequest(
            Unit attacker,
            Unit defender,
            HexTile attackerTile,
            HexTile defenderTile,
            bool isFlanking,
            bool isCounter,
            float skillDamageMultiplier = 1.0f,
            int? attackerRemainingMovePoints = null)
        {
            _attacker = attacker ?? throw new ArgumentNullException(nameof(attacker));
            _defender = defender ?? throw new ArgumentNullException(nameof(defender));
            _attackerTile = attackerTile ?? throw new ArgumentNullException(nameof(attackerTile));
            _defenderTile = defenderTile ?? throw new ArgumentNullException(nameof(defenderTile));
            _isFlanking = isFlanking;
            _isCounter = isCounter;
            _skillDamageMultiplier = skillDamageMultiplier > 0f ? skillDamageMultiplier : 1.0f;
            int rawRemainingMp = attackerRemainingMovePoints ?? attacker.RemainingMovePoints;
            _attackerRemainingMovePoints = rawRemainingMp > 0 ? rawRemainingMp : 0;
        }

        public Unit Attacker => _attacker;
        public Unit Defender => _defender;
        public HexTile AttackerTile => _attackerTile;
        public HexTile DefenderTile => _defenderTile;
        public bool IsFlanking => _isFlanking;
        public bool IsCounter => _isCounter;
        public float SkillDamageMultiplier => _skillDamageMultiplier;
        public int AttackerRemainingMovePoints => _attackerRemainingMovePoints;
    }
}
