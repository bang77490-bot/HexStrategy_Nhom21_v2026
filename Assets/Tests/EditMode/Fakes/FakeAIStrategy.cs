using System;
using HexStrategy.Core.Entities;
using HexStrategy.Core.Interfaces;

namespace HexStrategy.Tests.EditMode.Fakes
{
    public sealed class FakeAIStrategy : IAIStrategy
    {
        private readonly Func<BattleSession, Unit, AIAction> _decisionFunc;
        public int DecideCallCount { get; private set; }

        public FakeAIStrategy(Func<BattleSession, Unit, AIAction> decisionFunc = null)
        {
            _decisionFunc = decisionFunc;
        }

        public AIAction DecideAction(BattleSession session, Unit actingUnit)
        {
            DecideCallCount++;
            if (_decisionFunc != null)
            {
                return _decisionFunc(session, actingUnit);
            }

            return AIAction.CreateWait(actingUnit.Position, new[] { actingUnit.Position }, 0f);
        }
    }
}
