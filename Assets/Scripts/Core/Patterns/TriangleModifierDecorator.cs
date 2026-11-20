using System;
using HexStrategy.Core.Entities;
using HexStrategy.Core.Interfaces;
using HexStrategy.Core.Rules;

namespace HexStrategy.Core.Patterns
{
    public sealed class TriangleModifierDecorator : DamageCalculatorDecorator
    {
        private readonly float _advantageMultiplier;
        private readonly float _disadvantageMultiplier;

        public TriangleModifierDecorator(
            IDamageCalculator inner,
            float advantageMultiplier,
            float disadvantageMultiplier)
            : base(inner)
        {
            _advantageMultiplier = advantageMultiplier;
            _disadvantageMultiplier = disadvantageMultiplier;
        }

        public override DamageCalculation Evaluate(DamageRequest request)
        {
            DamageCalculation current = _inner.Evaluate(request);
            TriangleRelation relation = RuleEngine.GetTriangleRelation(
                request.Attacker.WeaponType,
                request.Defender.WeaponType);

            double factor = 1.0;
            if (relation == TriangleRelation.Advantage)
            {
                factor = Math.Round((double)_advantageMultiplier, 6);
            }
            else if (relation == TriangleRelation.Disadvantage)
            {
                factor = Math.Round((double)_disadvantageMultiplier, 6);
            }

            return current.WithTriangleRelation(relation, factor);
        }
    }
}
