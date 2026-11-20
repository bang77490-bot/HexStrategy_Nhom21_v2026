using System;
using HexStrategy.Core.Interfaces;

namespace HexStrategy.Core.Patterns
{
    public abstract class DamageCalculatorDecorator : IDamageCalculator
    {
        protected readonly IDamageCalculator _inner;

        protected DamageCalculatorDecorator(IDamageCalculator inner)
        {
            _inner = inner ?? throw new ArgumentNullException(nameof(inner));
        }

        public abstract DamageCalculation Evaluate(DamageRequest request);
    }
}
