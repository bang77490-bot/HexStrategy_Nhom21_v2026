namespace HexStrategy.Core.Interfaces
{
    public interface IRandomProvider
    {
        int NextInt(int minInclusive, int maxExclusive);
        double NextDouble();
    }
}
