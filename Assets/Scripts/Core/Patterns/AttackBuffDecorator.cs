using System;
using HexStrategy.Core.Interfaces;

namespace HexStrategy.Core.Patterns
{
    public sealed class AttackBuffDecorator : DamageCalculatorDecorator
    {
        public AttackBuffDecorator(IDamageCalculator inner)
            : base(inner)
        {
        }

        public override DamageCalculation Evaluate(DamageRequest request)
        {
            DamageCalculation current = _inner.Evaluate(request);
            double multiplier = Math.Round((double)request.Attacker.GetTotalAttackMultiplier(), 6);
            if (multiplier > 1.0)
            {
                return current.WithAttackMultiplier(multiplier);
            }

            return current;
        }
    }
}
