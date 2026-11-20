using System;
using HexStrategy.Core.Entities;
using HexStrategy.Core.Interfaces;

namespace HexStrategy.Core.Patterns
{
    public sealed class BaseDamageCalculator : IDamageCalculator
    {
        public DamageCalculation Evaluate(DamageRequest request)
        {
            double initialMultiplier = Math.Round((double)request.SkillDamageMultiplier, 6);
            return new DamageCalculation(
                request.Attacker.Atk,
                request.Defender.Def,
                initialMultiplier,
                0,
                0.0,
                TriangleRelation.Neutral,
                false,
                false);
        }
    }
}
