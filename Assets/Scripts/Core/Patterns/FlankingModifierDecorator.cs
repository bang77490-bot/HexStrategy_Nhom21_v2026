using System;
using HexStrategy.Core.Interfaces;

namespace HexStrategy.Core.Patterns
{
    public sealed class FlankingModifierDecorator : DamageCalculatorDecorator
    {
        private readonly float _flankingMultiplier;

        public FlankingModifierDecorator(IDamageCalculator inner, float flankingMultiplier)
            : base(inner)
        {
            _flankingMultiplier = flankingMultiplier;
        }

        public override DamageCalculation Evaluate(DamageRequest request)
        {
            DamageCalculation current = _inner.Evaluate(request);
            if (request.IsFlanking && !request.IsCounter)
            {
                return current.WithFlanking(Math.Round((double)_flankingMultiplier, 6));
            }

            return current;
        }
    }
}
