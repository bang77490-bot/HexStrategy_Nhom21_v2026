using HexStrategy.Core.Entities;

namespace HexStrategy.Core.Interfaces
{
    public interface IAIStrategy
    {
        AIAction DecideAction(BattleSession session, Unit actingUnit);
    }
}
