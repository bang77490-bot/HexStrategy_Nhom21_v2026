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
            double reduction = Math.Round((double)request.Defender.GetTotalDamageReduction(), 6);
            return current.WithGuardReduction(reduction);
        }
    }
}
