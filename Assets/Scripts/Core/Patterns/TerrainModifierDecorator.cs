using System;
using HexStrategy.Core.Entities;
using HexStrategy.Core.Interfaces;

namespace HexStrategy.Core.Patterns
{
    public sealed class TerrainModifierDecorator : DamageCalculatorDecorator
    {
        public TerrainModifierDecorator(IDamageCalculator inner)
            : base(inner)
        {
        }

        public override DamageCalculation Evaluate(DamageRequest request)
        {
            DamageCalculation current = _inner.Evaluate(request);
            int defBonus = request.DefenderTile.DefenseBonus;
            double atkFactor = Math.Round((double)request.AttackerTile.AttackMultiplier, 6);
            bool hasHillBonus = request.AttackerTile.TerrainType == TerrainType.Hill && atkFactor > 1.0;

            return current.WithTerrainModifiers(defBonus, atkFactor, hasHillBonus);
        }
    }
}
