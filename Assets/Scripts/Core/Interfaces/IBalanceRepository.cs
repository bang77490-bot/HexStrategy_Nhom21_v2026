using HexStrategy.Core.Entities;

namespace HexStrategy.Core.Interfaces
{
    public interface IBalanceRepository
    {
        BalanceConfig LoadBalanceConfig();
    }
}
