using HexStrategy.Core.Patterns;

namespace HexStrategy.Core.Interfaces
{
    public interface IDamageCalculator
    {
        DamageCalculation Evaluate(DamageRequest request);
    }
}
