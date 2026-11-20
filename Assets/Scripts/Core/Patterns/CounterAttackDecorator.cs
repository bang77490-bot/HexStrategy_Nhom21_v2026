using System;
using HexStrategy.Core.Interfaces;

namespace HexStrategy.Core.Patterns
{
    public sealed class CounterAttackDecorator : DamageCalculatorDecorator
    {
        private readonly float _counterMultiplier;

        public CounterAttackDecorator(IDamageCalculator inner, float counterMultiplier)
            : base(inner)
        {
            _counterMultiplier = counterMultiplier;
        }

        public override DamageCalculation Evaluate(DamageRequest request)
        {
            DamageCalculation current = _inner.Evaluate(request);
            if (request.IsCounter)
            {
                return current.WithAttackMultiplier(Math.Round((double)_counterMultiplier, 6));
            }

            return current;
        }
    }
}
