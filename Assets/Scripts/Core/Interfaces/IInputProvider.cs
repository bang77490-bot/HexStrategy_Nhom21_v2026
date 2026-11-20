using HexStrategy.Core.Entities;

namespace HexStrategy.Core.Interfaces
{
    public interface IInputProvider
    {
        bool HasPendingCommand();
        BattleCommand PollNextCommand();
    }
}
