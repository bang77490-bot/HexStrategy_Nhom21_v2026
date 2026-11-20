using System;
using System.Collections.Generic;
using HexStrategy.Core.Entities;
using HexStrategy.Core.Interfaces;

namespace HexStrategy.Tests.EditMode.Fakes
{
    public sealed class FakeInputProvider : IInputProvider
    {
        private readonly Queue<BattleCommand> _commands = new Queue<BattleCommand>();

        public void Enqueue(BattleCommand command)
        {
            _commands.Enqueue(command);
        }

        public bool HasPendingCommand()
        {
            return _commands.Count > 0;
        }

        public BattleCommand PollNextCommand()
        {
            if (_commands.Count == 0)
            {
                throw new InvalidOperationException("FakeInputProvider queue is empty.");
            }

            return _commands.Dequeue();
        }
    }
}
