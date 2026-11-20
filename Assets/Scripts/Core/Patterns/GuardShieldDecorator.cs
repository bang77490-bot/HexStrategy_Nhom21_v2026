using System;
using HexStrategy.Core.Interfaces;

namespace HexStrategy.Core.Patterns
{
    public sealed class GuardShieldDecorator : DamageCalculatorDecorator
    {
        public GuardShieldDecorator(IDamageCalculator inner)
            : base(inner)
        {
        }

        public override DamageCalculation Evaluate(DamageRequest request)
        {
            DamageCalculation current = _inner.Evaluate(request);
            int defBonus = request.Defender.GetTotalDefenseBonus();
            if (defBonus > 0)
            {
                current = current.WithDefenseBonus(defBonus);
            }

            double reduction = Math.Round((double)request.Defender.GetTotalDamageReduction(), 6);
            return current.WithGuardReduction(reduction);
        }
    }
}
