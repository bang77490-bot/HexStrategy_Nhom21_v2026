using System;
using HexStrategy.Core.Interfaces;

namespace HexStrategy.Core.Patterns
{
    /// <summary>
    /// Concrete Decorator (7th modifier in IDamageCalculator pipeline):
    /// Scales active attack power proportionally to the attacker's remaining MovePoints (MP).
    /// Standing still with full MP yields the strongest strike; moving multiple tiles reduces the bonus.
    /// Does not apply to counterattacks.
    /// </summary>
    public sealed class RemainingMpAttackDecorator : DamageCalculatorDecorator
    {
        private readonly float _bonusPerRemainingMp;

        public RemainingMpAttackDecorator(IDamageCalculator inner, float bonusPerRemainingMp)
            : base(inner)
        {
            _bonusPerRemainingMp = bonusPerRemainingMp > 0f ? bonusPerRemainingMp : 0f;
        }

        public override DamageCalculation Evaluate(DamageRequest request)
        {
            DamageCalculation current = _inner.Evaluate(request);
            if (request.IsCounter || _bonusPerRemainingMp <= 0f)
            {
                return current;
            }

            int remainingMp = request.AttackerRemainingMovePoints;
            if (remainingMp <= 0)
            {
                return current.WithRemainingMpBonus(0, 1.0, 0);
            }

            double bonusFraction = Math.Round((double)_bonusPerRemainingMp * remainingMp, 6);
            double multiplier = 1.0 + bonusFraction;
            int bonusPercent = (int)Math.Round(bonusFraction * 100.0, MidpointRounding.AwayFromZero);
            return current.WithRemainingMpBonus(remainingMp, multiplier, bonusPercent);
        }
    }
}
